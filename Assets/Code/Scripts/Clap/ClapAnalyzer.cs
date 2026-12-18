using System;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 마이크 소리를 받아 박수인지 판단하는 클래스. Unity 없이 테스트 가능.
    /// 판단 전에 낮은 소리(lowCutHz 아래)를 걸러 냄. 말소리는 대부분 낮은 소리라 크게 줄고, 박수는 거의 그대로 남음.
    /// 판단 기준 (약 3ms마다 소리 크기 확인):
    ///  - 소리가 threshold보다 커지면 박수인지 지켜보기 시작
    ///  - 80ms 안에 소리가 그 소리 최대 크기의 절반 아래로 줄고 20ms 그대로면 박수로 인정
    ///  - 80ms 넘게 크게 이어지면 말소리로 보고 무시
    ///  - 직전 박수 후 0.2초 안의 소리는 무시 (박수 한 번이 두 번 잡히는 것 방지)
    /// 시간은 샘플 개수로 계산. 샘플을 몇 개씩 나눠 넣어도 결과 동일.
    /// </summary>
    public sealed class ClapAnalyzer
    {
        /// <summary>큰 소리 하나에 대한 판단 결과.</summary>
        public enum Verdict
        {
            Clap,     // 박수로 인정
            TooLong,  // 너무 길게 이어져서 말소리로 보고 무시
            TooSoon,  // 직전 박수와 너무 가까워서 무시
        }

        /// <summary>판단 결과와 그 소리의 크기, 길이. 디버그 화면용.</summary>
        public readonly struct Report
        {
            public readonly Verdict Verdict;
            public readonly float Peak;
            public readonly float LengthSeconds;

            public Report(Verdict verdict, float peak, float lengthSeconds)
            {
                Verdict = verdict;
                Peak = peak;
                LengthSeconds = lengthSeconds;
            }
        }

        const int BlockSize = 128; // 44.1kHz 기준 약 3ms
        const float NoiseFloorTimeConstant = 1f;

        readonly ClapAnalyzerSettings settings;
        readonly int sampleRate;

        long clock;              // 지금까지 흐른 시간 (샘플 개수)
        int blockFill;
        float blockPeak;

        bool checkingSound;      // 큰 소리가 박수인지 지켜보는 중
        bool wasQuiet = true;    // 직전에 조용했는지. 큰 소리가 이어지는 중에는 새 박수로 안 봄
        long soundStart;
        long quietSince = -1;
        float soundPeak;
        long lastClapStart = long.MinValue / 2;
        bool noiseFloorReady;

        // 낮은 소리 거르기 필터 (2차 하이패스)
        float filterHz = -1f;
        bool filterOn;
        float b0, b1, b2, a1, a2;
        float x1, x2, y1, y2;

        public ClapAnalyzer(ClapAnalyzerSettings settings, int sampleRate)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
            this.sampleRate = sampleRate;
        }

        /// <summary>큰 소리 하나를 판단할 때마다 호출. 박수 인정, 무시 이유 확인용.</summary>
        public event Action<Report> SoundChecked;

        public int SampleRate => sampleRate;

        /// <summary>방금 넣은 샘플 중 가장 큰 소리 크기 (낮은 소리 거른 뒤). 레벨 미터용.</summary>
        public float CurrentLevel { get; private set; }

        /// <summary>방금 넣은 샘플 중 가장 큰 소리 크기 (거르기 전 원래 소리). 마이크 상태 확인용.</summary>
        public float RawLevel { get; private set; }

        /// <summary>조용할 때의 평균 소리 크기(주변 소음). 캘리브레이션용.</summary>
        public float NoiseFloor { get; private set; }

        public bool Process(float[] samples) => Process(samples, 0, samples.Length, out _);

        /// <summary>새 샘플 입력. 이번 입력 중 박수로 인정되면 true, peak는 그 박수의 최대 크기.</summary>
        public bool Process(float[] samples, int offset, int count, out float peak)
        {
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (offset < 0 || count < 0 || offset + count > samples.Length)
                throw new ArgumentOutOfRangeException(nameof(count));

            UpdateFilter();

            peak = 0f;
            bool clap = false;
            float inputPeak = 0f;
            float rawPeak = 0f;
            int end = offset + count;

            for (int i = offset; i < end; i++)
            {
                float raw = Math.Abs(samples[i]);
                if (raw > rawPeak) rawPeak = raw;
                float a = Math.Abs(Filter(samples[i]));
                if (a > inputPeak) inputPeak = a;
                if (a > blockPeak) blockPeak = a;
                clock++;

                if (++blockFill < BlockSize) continue;

                if (CheckBlock(blockPeak, clock, out float p))
                {
                    clap = true;
                    peak = p;
                }
                blockFill = 0;
                blockPeak = 0f;
            }

            if (count > 0)
            {
                CurrentLevel = inputPeak;
                RawLevel = rawPeak;
            }
            return clap;
        }

        /// <summary>못 읽고 건너뛴 샘플만큼 시간만 진행. 지켜보던 소리는 판단 포기.</summary>
        public void Skip(int sampleCount)
        {
            if (sampleCount <= 0) return;
            clock += sampleCount;
            blockFill = 0;
            blockPeak = 0f;
            x1 = x2 = y1 = y2 = 0f; // 끊긴 소리가 필터에 남지 않게 비움
            if (checkingSound)
            {
                checkingSound = false;
                wasQuiet = false;
            }
        }

        public void Reset()
        {
            clock = 0;
            blockFill = 0;
            blockPeak = 0f;
            checkingSound = false;
            wasQuiet = true;
            quietSince = -1;
            lastClapStart = long.MinValue / 2;
            CurrentLevel = 0f;
            RawLevel = 0f;
            NoiseFloor = 0f;
            noiseFloorReady = false;
            x1 = x2 = y1 = y2 = 0f;
        }

        /// <summary>가장 약한 박수(threshold 크기)의 세기.</summary>
        public const float MinStrength = 0.1f;

        /// <summary>
        /// 박수 크기 → 세기(0.1~1.0) 변환. threshold면 0.1, loudClapPeak 이상이면 1.0.
        /// 사람 귀처럼 비율(로그) 기준으로 계산. 그냥 비례로 나누면 약한 박수가 전부 0.1 근처로 몰림.
        /// </summary>
        public float PeakToStrength(float peak)
        {
            float lo = settings.ActiveThreshold;
            float hi = settings.loudClapPeak;
            if (hi <= lo || lo <= 0f) return 1f;
            if (peak <= lo) return MinStrength;
            if (peak >= hi) return 1f;
            double t = Math.Log(peak / lo) / Math.Log(hi / lo);
            return MinStrength + (1f - MinStrength) * (float)t;
        }

        /// <summary>약 3ms 구간 하나의 최대 크기로 판단 진행. 박수 인정 시 true.</summary>
        bool CheckBlock(float level, long blockEnd, out float peak)
        {
            peak = 0f;
            long blockStart = blockEnd - BlockSize;
            float threshold = settings.ActiveThreshold;
            float quietLevel = threshold * settings.quietRatio;

            if (!checkingSound)
            {
                if (level < quietLevel)
                {
                    wasQuiet = true;
                    UpdateNoiseFloor(level);
                }
                else if (level >= threshold)
                {
                    bool intervalOk = blockStart - lastClapStart >= Samples(settings.minClapIntervalSeconds);
                    if (wasQuiet && intervalOk)
                    {
                        checkingSound = true;
                        soundStart = blockStart;
                        soundPeak = level;
                        quietSince = -1;
                    }
                    else
                    {
                        if (wasQuiet) SoundChecked?.Invoke(new Report(Verdict.TooSoon, level, 0f));
                        wasQuiet = false; // 이어지는 소리의 끝부분을 새 박수로 착각하지 않게 함
                    }
                }
                return false;
            }

            if (level > soundPeak) soundPeak = level;

            // 소리가 끝났다고 보는 크기: 그 소리 최대 크기의 절반. 기준값이 낮아도 박수 울림(방 잔향)이 길게 잡히지 않게 함
            float endLevel = Math.Max(quietLevel, soundPeak * settings.quietRatio);
            if (level >= endLevel)
            {
                quietSince = -1;
                if (blockEnd - soundStart > Samples(settings.maxClapLengthSeconds))
                {
                    checkingSound = false; // 너무 길게 이어짐 → 말소리로 보고 무시
                    wasQuiet = false;
                    SoundChecked?.Invoke(new Report(Verdict.TooLong, soundPeak, Seconds(blockEnd - soundStart)));
                }
                return false;
            }

            if (quietSince < 0) quietSince = blockStart;
            if (blockEnd - quietSince < Samples(settings.quietConfirmSeconds)) return false;

            checkingSound = false;
            wasQuiet = true;
            lastClapStart = soundStart;
            peak = soundPeak;
            SoundChecked?.Invoke(new Report(Verdict.Clap, soundPeak, Seconds(quietSince - soundStart)));
            return true;
        }

        /// <summary>lowCutHz가 바뀌었으면 필터 계수 다시 계산 (플레이 중 인스펙터 조절 반영).</summary>
        void UpdateFilter()
        {
            float hz = settings.lowCutHz;
            if (hz == filterHz) return;
            filterHz = hz;
            filterOn = hz > 0f && hz < sampleRate * 0.45f;
            if (!filterOn) return;

            // 2차 버터워스 하이패스 (RBJ Audio EQ Cookbook 공식)
            double w0 = 2.0 * Math.PI * hz / sampleRate;
            double cos = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2.0 * 0.7071067811865476);
            double a0 = 1.0 + alpha;
            b0 = (float)((1.0 + cos) / 2.0 / a0);
            b1 = (float)(-(1.0 + cos) / a0);
            b2 = b0;
            a1 = (float)(-2.0 * cos / a0);
            a2 = (float)((1.0 - alpha) / a0);
        }

        float Filter(float x)
        {
            if (!filterOn) return x;
            float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1;
            x1 = x;
            y2 = y1;
            y1 = y;
            return y;
        }

        void UpdateNoiseFloor(float level)
        {
            if (!noiseFloorReady)
            {
                NoiseFloor = level;
                noiseFloorReady = true;
                return;
            }
            float alpha = BlockSize / (sampleRate * NoiseFloorTimeConstant);
            NoiseFloor += (level - NoiseFloor) * alpha;
        }

        long Samples(float seconds) => (long)Math.Round(seconds * sampleRate);

        float Seconds(long samples) => (float)samples / sampleRate;
    }
}
