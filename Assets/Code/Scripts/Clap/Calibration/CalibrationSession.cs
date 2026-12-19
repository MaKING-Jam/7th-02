using System;
using System.Collections.Generic;

namespace CurtainCall.Clap
{
    /// <summary>캘리브레이션 중 센 박수 하나. 최대 크기는 기준값에, 평균 크기는 세기 범위에 씀.</summary>
    public readonly struct ClapSample
    {
        public readonly float Peak;
        public readonly float Average;

        public ClapSample(float peak, float average)
        {
            Peak = peak;
            Average = average;
        }
    }

    /// <summary>캘리브레이션 결과. 기준값은 박수 판단에, 작은/큰 박수 평균 크기는 세기 0.1/1.0 기준에 씀.</summary>
    public readonly struct CalibrationResult
    {
        public readonly float Threshold;
        public readonly float SoftAverage;     // 세기 0.1 기준 평균 크기
        public readonly float LoudAverage;     // 세기 1.0 기준 평균 크기
        public readonly float NoiseFloor;      // 평소 소음 크기
        public readonly float NoisePeak;       // 가끔 튀는 소음 크기 (키보드, 컵, 말소리 끝 등)
        public readonly float SoftMedian;      // 작은 박수 최대 크기 중간값
        public readonly float LoudMedian;      // 큰 박수 최대 크기 중간값
        public readonly bool RangeTooNarrow;   // 작은 박수와 큰 박수 평균 크기 차이가 너무 작음

        public CalibrationResult(float threshold, float softAverage, float loudAverage, float noiseFloor, float noisePeak,
                                 float softMedian, float loudMedian, bool rangeTooNarrow)
        {
            Threshold = threshold;
            SoftAverage = softAverage;
            LoudAverage = loudAverage;
            NoiseFloor = noiseFloor;
            NoisePeak = noisePeak;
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

        [UnityEngine.Tooltip("세기 1.0 기준 위치. 작은 박수(0)에서 큰 박수(1) 사이 어디부터 1.0으로 볼지. 낮을수록 약하게 쳐도 1.0.")]
        [UnityEngine.Range(0.3f, 1f)] public float loudReach = CalibrationSession.DefaultLoudReach;
    }

    /// <summary>
    /// 캘리브레이션 진행: 소음 재기 → 작은 박수 → 큰 박수 → 결과 계산.
    /// 박수 세기는 기존 박수 판단(ClapAnalyzer)에 임시 기준값만 넣어 재사용. 짧은 소리 규칙, 0.1초 간격 규칙 그대로.
    /// 임시 기준값은 평소 소음과 튀는 소음 둘 다보다 위로 잡음. 키보드, 컵 소리 같은 짧은 잡음이 박수로 세어지지 않게 함.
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
        const float SoftMargin = 0.7f;          // 기준값 = 가장 작은 작은 박수 × 0.7. 조금 더 작은 박수도 인식되게 여유
        const float NoiseFloorMargin = 2f;      // 기준값은 평소 소음의 2배 이상
        const float NoisePeakMargin = 1.5f;     // 기준값은 튀는 소음의 1.5배 이상
        const float CountingNoiseMargin = 3f;   // 박수 셀 때는 평소 소음의 3배 이상
        const float LoudCountingRatio = 0.5f;   // 큰 박수 셀 때는 작은 박수 중간값의 절반 이상
        const float MinRangeRatio = 1.3f;       // 큰 박수 평균 크기가 작은 박수의 1.3배는 돼야 함
        const float MinAverage = 0.001f;        // 세기 기준 평균 크기 최소값
        public const float DefaultLoudReach = 1f;
        const float TooNoisyLevel = 0.9f;       // 박수 세는 기준이 이 값을 넘으면 박수를 구분할 수 없음
        const float HighNoiseLevel = 0.3f;

        readonly ClapAnalyzerSettings source;
        readonly CalibrationOptions options;
        readonly int sampleRate;
        readonly NoiseMeter noiseMeter;
        readonly List<ClapSample> softClaps = new List<ClapSample>();
        readonly List<ClapSample> loudClaps = new List<ClapSample>();

        ClapAnalyzerSettings countingSettings;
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

        /// <summary>박수 단계에서 큰 소리 하나를 판단할 때마다 호출. 현장 확인용 기록.</summary>
        public event Action<Step, ClapAnalyzer.Report> SoundChecked;

        public Step CurrentStep { get; private set; } = Step.Noise;

        /// <summary>시간 초과가 난 단계 (SoftClaps 또는 LoudClaps).</summary>
        public Step TimedOutStep { get; private set; }

        public CalibrationOptions Options => options;

        /// <summary>평소 소음 크기.</summary>
        public float NoiseFloor { get; private set; }

        /// <summary>가끔 튀는 소음 크기.</summary>
        public float NoisePeak { get; private set; }

        /// <summary>박수를 셀 때 쓰는 임시 기준값. 큰 박수 단계에서는 작은 박수 크기에 맞춰 올라감.</summary>
        public float CountingThreshold => countingSettings?.threshold ?? 0f;

        public IReadOnlyList<ClapSample> SoftClaps => softClaps;

        public IReadOnlyList<ClapSample> LoudClaps => loudClaps;

        public CalibrationResult Result { get; private set; }

        /// <summary>마지막으로 넣은 소리 중 가장 큰 크기. 레벨 미터용.</summary>
        public float CurrentLevel { get; private set; }

        /// <summary>지금 단계에서 흐른 시간(초).</summary>
        public float StepElapsed => (float)(clock - stepStart) / sampleRate;

        /// <summary>주변 소음이 꽤 큰지. 박수 크기와 상관없이 잰 소음으로만 판단. 시간 초과 안내 문구를 고를 때 사용.</summary>
        public bool NoiseIsHigh => NoiseLimit(NoiseFloor, NoisePeak, CountingNoiseMargin) >= HighNoiseLevel;

        public void Feed(float[] samples, int offset, int count)
        {
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (offset < 0 || count < 0 || offset + count > samples.Length)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (count == 0) return;

            // 약 3ms씩 잘라 처리. 자르는 위치가 시간 기준이라 나눠 넣는 크기와 상관없이 결과 동일
            float loudest = 0f;
            int end = offset + count;
            while (offset < end)
            {
                int slice = Math.Min(end - offset, NoiseMeter.BlockSize - (int)(clock % NoiseMeter.BlockSize));
                loudest = Math.Max(loudest, FeedSlice(samples, offset, slice));
                offset += slice;
                clock += slice;
                if (clock % NoiseMeter.BlockSize == 0) CheckStepTime(); // 단계는 3ms 구간 경계에서만 바뀜. 나눠 넣는 크기와 상관없이 결과 동일
            }
            CurrentLevel = loudest;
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

        /// <summary>조각 하나 처리. 그 조각의 소리 크기를 돌려줌.</summary>
        float FeedSlice(float[] samples, int offset, int count)
        {
            switch (CurrentStep)
            {
                case Step.Noise:
                    noiseMeter.Feed(samples, offset, count);
                    return noiseMeter.CurrentLevel;

                case Step.SoftClaps:
                case Step.LoudClaps:
                    if (clapCounter.Process(samples, offset, count, out float peak))
                        CountClap(new ClapSample(peak, clapCounter.LastClapAverage));
                    return clapCounter.CurrentLevel;

                case Step.Done:
                    if (tester.Process(samples, offset, count, out _))
                        TestClapHeard?.Invoke(tester.AverageToStrength(tester.LastClapAverage));
                    return tester.CurrentLevel;

                default:
                    return 0f;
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
            NoisePeak = noiseMeter.NoisePeak;

            countingSettings = source.Clone();
            countingSettings.threshold = NoiseLimit(NoiseFloor, NoisePeak, CountingNoiseMargin);
            countingSettings.thresholdScale = 1f;
            if (countingSettings.threshold >= TooNoisyLevel)
            {
                CurrentStep = Step.TooNoisy;
                return;
            }

            clapCounter = new ClapAnalyzer(countingSettings, sampleRate);
            clapCounter.SoundChecked += report => SoundChecked?.Invoke(CurrentStep, report);
            BeginStep(Step.SoftClaps);
        }

        void CountClap(ClapSample clap)
        {
            if (CurrentStep == Step.SoftClaps)
            {
                softClaps.Add(clap);
                if (softClaps.Count < options.softClaps) return;

                countingSettings.threshold = Math.Max(countingSettings.threshold, LoudCountingLevel(Peaks(softClaps)));
                BeginStep(Step.LoudClaps);
                return;
            }

            loudClaps.Add(clap);
            if (loudClaps.Count < options.loudClaps) return;

            Result = Compute(NoiseFloor, NoisePeak, softClaps, loudClaps, options.loudReach);
            if (Result.RangeTooNarrow) CurrentStep = Step.RangeTooNarrow;
            else Finish();
        }

        void Finish()
        {
            var testSettings = source.Clone();
            testSettings.threshold = Result.Threshold;
            testSettings.softClapAverage = Result.SoftAverage;
            testSettings.loudClapAverage = Result.LoudAverage;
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
        /// 큰 박수로 셀 최소 크기: 가장 작은 작은 박수, 작은 박수 중간값 × 0.5 중 큰 값.
        /// 작은 박수를 세게 쳐도 큰 박수가 막히지 않고, 잡음이 작은 박수로 섞여도 너무 낮아지지 않게 함.
        /// </summary>
        static float LoudCountingLevel(IReadOnlyList<float> softPeaks) =>
            Math.Max(NoiseMeter.PercentileOf(softPeaks, 0f), Median(softPeaks) * LoudCountingRatio);

        /// <summary>
        /// 잡음보다 확실히 큰 크기: 평소 소음 × floorMargin, 튀는 소음 × 1.5, 0.02 중 가장 큰 값.
        /// 박수 셀 때는 floorMargin 3, 최종 기준값은 2 사용.
        /// </summary>
        static float NoiseLimit(float noiseFloor, float noisePeak, float floorMargin) =>
            Math.Max(Math.Max(noiseFloor * floorMargin, noisePeak * NoisePeakMargin), MinThreshold);

        /// <summary>
        /// 결과 계산.
        ///  - 기준값 = 가장 작은 작은 박수 최대 크기 × 0.7 (최소: 평소 소음 × 2, 튀는 소음 × 1.5, 0.02)
        ///    가장 작게 친 박수도 인식되게 맞춤. 잡음은 박수 셀 때 이미 걸러짐
        ///  - 세기 0.1 기준 = 작은 박수 평균 크기 중간값. 유난히 약한 박수 하나 때문에 작은 박수 세기가 높게 나오지 않게 함
        ///  - 세기 1.0 기준 = 작은 박수에서 큰 박수까지의 loudReach 지점 (비율 기준). 1이면 큰 박수 중간값
        ///  - 큰 박수 평균 크기가 작은 박수의 1.3배보다 작으면 크기 차이가 작다고 표시
        /// </summary>
        public static CalibrationResult Compute(float noiseFloor, float noisePeak,
                                                IReadOnlyList<ClapSample> softClaps, IReadOnlyList<ClapSample> loudClaps,
                                                float loudReach = DefaultLoudReach)
        {
            var softPeaks = Peaks(softClaps);
            float softest = NoiseMeter.PercentileOf(softPeaks, 0f);
            float threshold = Math.Max(softest * SoftMargin, NoiseLimit(noiseFloor, noisePeak, NoiseFloorMargin));
            threshold = Math.Min(threshold, 1f);

            float softMedian = Math.Max(Median(Averages(softClaps)), MinAverage);
            float loudMedian = Math.Max(Median(Averages(loudClaps)), MinAverage);
            bool narrow = loudMedian < softMedian * MinRangeRatio;

            float reach = Math.Max(0f, Math.Min(1f, loudReach));
            float loudAnchor = softMedian * (float)Math.Pow(Math.Max(loudMedian / softMedian, 1f), reach);
            loudAnchor = Math.Max(loudAnchor, softMedian * MinRangeRatio);

            return new CalibrationResult(threshold, softMedian, loudAnchor, noiseFloor, noisePeak,
                                         Median(softPeaks), Median(Peaks(loudClaps)), narrow);
        }

        /// <summary>크기 차이가 작을 때 대신 쓰는 결과. 세기 1.0 기준을 작은 박수 평균 크기 × 2로 잡음.</summary>
        public static CalibrationResult WithWideRange(CalibrationResult r)
        {
            float loudAverage = Math.Max(r.LoudAverage, r.SoftAverage * 2f);
            return new CalibrationResult(r.Threshold, r.SoftAverage, loudAverage, r.NoiseFloor, r.NoisePeak,
                                         r.SoftMedian, r.LoudMedian, false);
        }

        /// <summary>
        /// "그대로 하기" 전 1초 확인용. 저장할 때보다 시끄러워졌는지.
        /// 평소 소음이 저장값의 2배를 넘거나, 튀는 소음이 지금 기준값에 닿을 만큼 크면 true.
        /// </summary>
        public static bool IsNoisierThanSaved(float noiseFloor, float noisePeak, float savedNoiseFloor, float threshold)
        {
            if (noiseFloor > Math.Max(savedNoiseFloor * NoiseFloorMargin, MinThreshold)) return true;
            return threshold > 0f && noisePeak * NoisePeakMargin > threshold;
        }

        public static float Median(IReadOnlyList<float> values) => NoiseMeter.PercentileOf(values, 0.5f);

        static float[] Peaks(IReadOnlyList<ClapSample> claps)
        {
            var result = new float[claps.Count];
            for (int i = 0; i < result.Length; i++) result[i] = claps[i].Peak;
            return result;
        }

        static float[] Averages(IReadOnlyList<ClapSample> claps)
        {
            var result = new float[claps.Count];
            for (int i = 0; i < result.Length; i++) result[i] = claps[i].Average;
            return result;
        }
    }
}
