using System;
using System.Collections.Generic;

namespace CurtainCall.Clap
{
    /// <summary>캘리브레이션 결과. 기준값은 박수 판단에, Loud는 세기 1.0 기준에 씀.</summary>
    public readonly struct CalibrationResult
    {
        public readonly float Threshold;
        public readonly float LoudPeak;
        public readonly float NoiseFloor;
        public readonly float SoftMedian;
        public readonly float LoudMedian;
        public readonly bool RangeTooNarrow;   // 작은 박수와 큰 박수 차이가 너무 작음

        public CalibrationResult(float threshold, float loudPeak, float noiseFloor,
                                 float softMedian, float loudMedian, bool rangeTooNarrow)
        {
            Threshold = threshold;
            LoudPeak = loudPeak;
            NoiseFloor = noiseFloor;
            SoftMedian = softMedian;
            LoudMedian = loudMedian;
            RangeTooNarrow = rangeTooNarrow;
        }
    }

    /// <summary>캘리브레이션 횟수와 시간. 컨트롤러 인스펙터에서 바꿀 수 있음.</summary>
    [Serializable]
    public sealed class CalibrationOptions
    {
        public float noiseSeconds = 3f;
        public int softClaps = 3;
        public int loudClaps = 3;
        public float clapTimeoutSeconds = 10f;
    }

    /// <summary>
    /// 캘리브레이션 진행: 소음 재기 → 작은 박수 → 큰 박수 → 결과 계산.
    /// 박수 세기는 기존 박수 판단(ClapAnalyzer)에 임시 기준값만 넣어 재사용. 짧은 소리 규칙, 0.2초 간격 규칙 그대로.
    /// 시간은 샘플 개수로 계산. 샘플을 몇 개씩 나눠 넣어도 결과 동일. Unity 없이 테스트 가능.
    /// </summary>
    public sealed class CalibrationSession
    {
        public enum Step
        {
            Noise,           // 조용히 소음 재는 중
            SoftClaps,       // 작은 박수 세는 중
            LoudClaps,       // 큰 박수 세는 중
            Done,            // 끝. 이후 박수는 새 기준값으로 시험 인식
            ClapTimeout,     // 정해진 시간 안에 박수가 다 안 들어옴
            TooNoisy,        // 주변이 너무 시끄러워 박수를 구분할 수 없음
            RangeTooNarrow,  // 작은 박수와 큰 박수 크기 차이가 너무 작음
        }

        public const float MinThreshold = 0.02f;
        const float SoftMargin = 0.7f;          // 기준값 = 작은 박수 × 0.7. 조금 더 작은 박수도 인식되게 여유
        const float NoiseMarginForThreshold = 2f;
        const float NoiseMarginForCounting = 3f;
        const float MinRangeRatio = 1.3f;       // 큰 박수가 작은 박수의 1.3배는 돼야 함
        const float TooNoisyLevel = 0.9f;       // 소음 × 3이 이 값을 넘으면 박수를 구분할 수 없음
        const float HighNoiseLevel = 0.1f;

        readonly ClapAnalyzerSettings source;
        readonly CalibrationOptions options;
        readonly int sampleRate;
        readonly NoiseMeter noiseMeter;
        readonly List<float> softPeaks = new List<float>();
        readonly List<float> loudPeaks = new List<float>();

        ClapAnalyzer clapCounter;   // 박수 단계용 (임시 기준값)
        ClapAnalyzer tester;        // 끝난 뒤 시험용 (새 기준값)
        long clock;
        long stepStart;

        public CalibrationSession(ClapAnalyzerSettings source, int sampleRate, CalibrationOptions options = null)
        {
            this.source = source ?? throw new ArgumentNullException(nameof(source));
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
            this.sampleRate = sampleRate;
            this.options = options ?? new CalibrationOptions();
            noiseMeter = new NoiseMeter(source, sampleRate);
        }

        /// <summary>끝난 뒤 박수를 쳐 보면 호출. 인자는 새 기준값으로 계산한 세기 0.1~1.</summary>
        public event Action<float> TestClapHeard;

        public Step CurrentStep { get; private set; } = Step.Noise;

        /// <summary>시간 초과가 난 단계 (SoftClaps 또는 LoudClaps).</summary>
        public Step TimedOutStep { get; private set; }

        public CalibrationOptions Options => options;

        public float NoiseFloor { get; private set; }

        /// <summary>박수를 셀 때 쓰는 임시 기준값.</summary>
        public float CountingThreshold { get; private set; }

        public IReadOnlyList<float> SoftPeaks => softPeaks;

        public IReadOnlyList<float> LoudPeaks => loudPeaks;

        public CalibrationResult Result { get; private set; }

        /// <summary>지금 소리 크기. 레벨 미터용.</summary>
        public float CurrentLevel { get; private set; }

        /// <summary>지금 단계에서 흐른 시간(초).</summary>
        public float StepElapsed => (float)(clock - stepStart) / sampleRate;

        /// <summary>소음이 꽤 큰지. 시간 초과 안내 문구를 고를 때 사용.</summary>
        public bool NoiseIsHigh => NoiseFloor >= HighNoiseLevel;

        public void Feed(float[] samples, int offset, int count)
        {
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (offset < 0 || count < 0 || offset + count > samples.Length)
                throw new ArgumentOutOfRangeException(nameof(count));

            // 약 3ms씩 잘라 처리. 자르는 위치가 시간 기준이라 나눠 넣는 크기와 상관없이 결과 동일
            int end = offset + count;
            while (offset < end)
            {
                int slice = Math.Min(end - offset, NoiseMeter.BlockSize - (int)(clock % NoiseMeter.BlockSize));
                FeedSlice(samples, offset, slice);
                offset += slice;
                clock += slice;
                CheckStepTime();
            }
        }

        /// <summary>못 읽고 건너뛴 샘플만큼 시간만 진행.</summary>
        public void Skip(int sampleCount)
        {
            if (sampleCount <= 0) return;
            clapCounter?.Skip(sampleCount);
            tester?.Skip(sampleCount);
            clock += sampleCount;
            CheckStepTime();
        }

        /// <summary>크기 차이가 작다는 안내 뒤 "이대로 진행"을 골랐을 때. 세기 1.0 기준을 작은 박수 × 2로 잡고 끝냄.</summary>
        public void AcceptNarrowRange()
        {
            if (CurrentStep != Step.RangeTooNarrow) return;
            Result = WithWideRange(Result);
            Finish();
        }

        void FeedSlice(float[] samples, int offset, int count)
        {
            switch (CurrentStep)
            {
                case Step.Noise:
                    noiseMeter.Feed(samples, offset, count);
                    CurrentLevel = noiseMeter.CurrentLevel;
                    break;

                case Step.SoftClaps:
                case Step.LoudClaps:
                    if (clapCounter.Process(samples, offset, count, out float peak)) CountClap(peak);
                    CurrentLevel = clapCounter.CurrentLevel;
                    break;

                case Step.Done:
                    if (tester.Process(samples, offset, count, out float testPeak))
                        TestClapHeard?.Invoke(tester.PeakToStrength(testPeak));
                    CurrentLevel = tester.CurrentLevel;
                    break;
            }
        }

        void CheckStepTime()
        {
            switch (CurrentStep)
            {
                case Step.Noise:
                    if (StepElapsed >= options.noiseSeconds) FinishNoise();
                    break;
                case Step.SoftClaps:
                case Step.LoudClaps:
                    if (StepElapsed >= options.clapTimeoutSeconds)
                    {
                        TimedOutStep = CurrentStep;
                        CurrentStep = Step.ClapTimeout;
                    }
                    break;
            }
        }

        void FinishNoise()
        {
            NoiseFloor = noiseMeter.NoiseFloor;
            if (NoiseFloor * NoiseMarginForCounting >= TooNoisyLevel)
            {
                CurrentStep = Step.TooNoisy;
                return;
            }

            CountingThreshold = Math.Max(NoiseFloor * NoiseMarginForCounting, MinThreshold);
            var counting = source.Clone();
            counting.threshold = CountingThreshold;
            counting.thresholdScale = 1f;
            clapCounter = new ClapAnalyzer(counting, sampleRate);
            BeginStep(Step.SoftClaps);
        }

        void CountClap(float peak)
        {
            if (CurrentStep == Step.SoftClaps)
            {
                softPeaks.Add(peak);
                if (softPeaks.Count >= options.softClaps) BeginStep(Step.LoudClaps);
                return;
            }

            loudPeaks.Add(peak);
            if (loudPeaks.Count < options.loudClaps) return;

            Result = Compute(NoiseFloor, softPeaks, loudPeaks);
            if (Result.RangeTooNarrow) CurrentStep = Step.RangeTooNarrow;
            else Finish();
        }

        void Finish()
        {
            var testSettings = source.Clone();
            testSettings.threshold = Result.Threshold;
            testSettings.loudClapPeak = Result.LoudPeak;
            testSettings.thresholdScale = 1f;
            tester = new ClapAnalyzer(testSettings, sampleRate);
            BeginStep(Step.Done);
        }

        void BeginStep(Step step)
        {
            CurrentStep = step;
            stepStart = clock;
        }

        /// <summary>
        /// 결과 계산.
        ///  - 기준값 = 작은 박수 중간값 × 0.7 (최소: 소음 × 2, 0.02)
        ///  - 세기 1.0 기준 = 큰 박수 중간값 (최소: 기준값 × 1.5, 최대 1)
        ///  - 큰 박수가 작은 박수의 1.3배보다 작으면 크기 차이가 작다고 표시
        /// </summary>
        public static CalibrationResult Compute(float noiseFloor, IReadOnlyList<float> softPeaks, IReadOnlyList<float> loudPeaks)
        {
            float soft = Median(softPeaks);
            float loud = Median(loudPeaks);
            float threshold = Math.Max(soft * SoftMargin, Math.Max(noiseFloor * NoiseMarginForThreshold, MinThreshold));
            threshold = Math.Min(threshold, 1f);
            float loudPeak = Math.Min(Math.Max(loud, threshold * 1.5f), 1f);
            bool narrow = loud < soft * MinRangeRatio;
            return new CalibrationResult(threshold, loudPeak, noiseFloor, soft, loud, narrow);
        }

        /// <summary>크기 차이가 작을 때 대신 쓰는 결과. 세기 1.0 기준을 작은 박수 × 2로 잡음.</summary>
        public static CalibrationResult WithWideRange(CalibrationResult r)
        {
            float loudPeak = Math.Min(Math.Max(r.SoftMedian * 2f, r.Threshold * 1.5f), 1f);
            return new CalibrationResult(r.Threshold, loudPeak, r.NoiseFloor, r.SoftMedian, r.LoudMedian, false);
        }

        public static float Median(IReadOnlyList<float> values) => NoiseMeter.PercentileOf(values, 0.5f);
    }
}
