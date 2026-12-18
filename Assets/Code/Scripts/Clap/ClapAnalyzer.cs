using System;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 마이크 소리로 박수 판단. Unity 없이 테스트 가능.
    ///  - 낮은 소리(lowCutHz 아래)를 거른 뒤 판단. 말소리는 줄고 박수는 남음
    ///  - threshold를 넘은 소리가 80ms 안에 끝나면 박수, 더 길면 말소리로 보고 무시
    ///  - 직전 박수 후 0.1초 안의 소리는 무시
    ///  - 0.25초 안의 소리는 직전 박수 절반보다 작으면 울림으로 보고 무시. 연타는 세기가 비슷해서 인정
    ///  - 박수 울림이 남아 있어도 소리가 다시 2배 넘게 커지면 새 박수로 봄 (연타)
    ///  - 세기는 박수 시작 후 20ms 동안의 평균 크기로 계산
    /// </summary>
    public sealed class ClapAnalyzer
    {
        public enum Verdict
        {
            Clap,     // 박수로 인정
            TooLong,  // 너무 길어서 말소리로 보고 무시
            TooSoon,  // 직전 박수와 너무 가까워서 무시
            Echo,     // 직전 박수의 울림으로 보고 무시
        }

        /// <summary>큰 소리 하나의 판단 결과. 디버그 화면용.</summary>
        public readonly struct Report
        {
            public readonly Verdict Verdict;
            public readonly float Peak;
            public readonly float Average;
            public readonly float LengthSeconds;
            public readonly float GapSeconds; // 직전 박수 시작부터 이 소리 시작까지

            public Report(Verdict verdict, float peak, float average, float lengthSeconds, float gapSeconds)
            {
                Verdict = verdict;
                Peak = peak;
                Average = average;
                LengthSeconds = lengthSeconds;
                GapSeconds = gapSeconds;
            }
        }

        const int BlockSize = 128; // 44.1kHz 기준 약 3ms
        const float NoiseFloorTimeConstant = 1f;
        const float AverageWindowSeconds = 0.02f;
        const float RiseRatio = 2f;  // 울림 중 새 박수로 볼 만큼 다시 커지는 배수

        readonly ClapAnalyzerSettings settings;
        readonly int sampleRate;
        readonly int averageWindowBlocks;

        long clock;              // 지금까지 흐른 시간 (샘플 개수)
        int blockFill;
        float blockPeak;
        float blockSquares;      // 지금 구간의 소리 제곱 합
        double soundSquares;     // 지켜보는 소리의 처음 20ms 소리 제곱 합

        bool checkingSound;      // 큰 소리가 박수인지 지켜보는 중
        bool wasQuiet = true;    // 직전에 조용했는지
        bool afterClap;          // 직전 소리가 박수였는지. 말소리 뒤에는 다시 조용해져야 새 박수
        float dipLevel = float.MaxValue; // 직전 박수 뒤 가장 작았던 소리
        long soundStart;
        long quietSince = -1;
        float soundPeak;
        long lastClapStart = long.MinValue / 2;
        float lastClapPeak;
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
            averageWindowBlocks = Math.Max(1, (int)Math.Round(AverageWindowSeconds * sampleRate / BlockSize));
        }

        /// <summary>큰 소리 하나를 판단할 때마다 호출.</summary>
        public event Action<Report> SoundChecked;

        public int SampleRate => sampleRate;

        /// <summary>방금 넣은 샘플 중 가장 큰 소리 (거른 뒤). 레벨 미터용.</summary>
        public float CurrentLevel { get; private set; }

        /// <summary>방금 넣은 샘플 중 가장 큰 소리 (거르기 전). 마이크 상태 확인용.</summary>
        public float RawLevel { get; private set; }

        /// <summary>조용할 때의 평균 소리 크기 (주변 소음).</summary>
        public float NoiseFloor { get; private set; }

        /// <summary>마지막 박수의 평균 크기. 세기 계산용.</summary>
        public float LastClapAverage { get; private set; }

        public bool Process(float[] samples) => Process(samples, 0, samples.Length, out _);

        /// <summary>새 샘플 입력. 박수가 인정되면 true, peak는 그 박수의 최대 크기.</summary>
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
                blockSquares += a * a;
                clock++;

                if (++blockFill < BlockSize) continue;

                if (CheckBlock(blockPeak, blockSquares, clock, out float p))
                {
                    clap = true;
                    peak = p;
                }
                blockFill = 0;
                blockPeak = 0f;
                blockSquares = 0f;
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
            blockSquares = 0f;
            x1 = x2 = y1 = y2 = 0f; // 끊긴 소리가 필터에 남지 않게 비움
            if (checkingSound)
            {
                checkingSound = false;
                wasQuiet = false;
                afterClap = false;
            }
        }

        public void Reset()
        {
            clock = 0;
            blockFill = 0;
            blockPeak = 0f;
            blockSquares = 0f;
            LastClapAverage = 0f;
            checkingSound = false;
            wasQuiet = true;
            quietSince = -1;
            lastClapStart = long.MinValue / 2;
            lastClapPeak = 0f;
            afterClap = false;
            dipLevel = float.MaxValue;
            CurrentLevel = 0f;
            RawLevel = 0f;
            NoiseFloor = 0f;
            noiseFloorReady = false;
            x1 = x2 = y1 = y2 = 0f;
        }

        /// <summary>가장 약한 박수의 세기.</summary>
        public const float MinStrength = 0.1f;

        /// <summary>
        /// 평균 크기 → 세기(0.1~1.0). softClapAverage 이하면 0.1, loudClapAverage 이상이면 1.0.
        /// 비율(로그) 기준이라 약한 박수가 0.1 근처로 몰리지 않음.
        /// </summary>
        public float AverageToStrength(float average)
        {
            float lo = settings.softClapAverage;
            float hi = settings.loudClapAverage;
            if (hi <= lo || lo <= 0f) return 1f;
            if (average <= lo) return MinStrength;
            if (average >= hi) return 1f;
            double t = Math.Log(average / lo) / Math.Log(hi / lo);
            return MinStrength + (1f - MinStrength) * (float)t;
        }

        float SoundAverage() => (float)Math.Sqrt(soundSquares / (averageWindowBlocks * BlockSize));

        /// <summary>약 3ms 구간 하나로 판단 진행. 박수 인정 시 true.</summary>
        bool CheckBlock(float level, float squares, long blockEnd, out float peak)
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
                    long gap = blockStart - lastClapStart;
                    // 박수 뒤 울림이 남아 있어도, 울림 중 가장 작았던 때보다 2배 넘게 커지면 새 박수 시작
                    bool rose = afterClap && level >= dipLevel * RiseRatio;
                    if ((wasQuiet || rose) && gap >= Samples(settings.minClapGapSeconds))
                    {
                        checkingSound = true;
                        soundStart = blockStart;
                        soundPeak = level;
                        soundSquares = squares;
                        quietSince = -1;
                    }
                    else
                    {
                        if (wasQuiet) SoundChecked?.Invoke(new Report(Verdict.TooSoon, level, 0f, 0f, Seconds(gap)));
                        wasQuiet = false; // 이어지는 소리의 끝부분을 새 박수로 보지 않음
                    }
                }
                if (level < dipLevel) dipLevel = level;
                return false;
            }

            if (level > soundPeak) soundPeak = level;
            if (blockStart - soundStart < averageWindowBlocks * BlockSize) soundSquares += squares;

            // 소리 끝 기준: 그 소리 최대 크기의 절반. 방 울림이 길게 잡히지 않게 함
            float endLevel = Math.Max(quietLevel, soundPeak * settings.quietRatio);
            if (level >= endLevel)
            {
                quietSince = -1;
                if (blockEnd - soundStart > Samples(settings.maxClapLengthSeconds))
                {
                    checkingSound = false;
                    wasQuiet = false;
                    afterClap = false; // 말소리 뒤에는 조용해져야 새 박수
                    SoundChecked?.Invoke(new Report(Verdict.TooLong, soundPeak, SoundAverage(),
                                                    Seconds(blockEnd - soundStart), Seconds(soundStart - lastClapStart)));
                }
                return false;
            }

            if (quietSince < 0) quietSince = blockStart;
            if (blockEnd - quietSince < Samples(settings.quietConfirmSeconds)) return false;

            checkingSound = false;
            wasQuiet = true;
            long gapSamples = soundStart - lastClapStart;
            float length = Seconds(quietSince - soundStart);

            // 직전 박수 직후의 작은 소리는 울림으로 보고 무시
            if (gapSamples < Samples(settings.echoGuardSeconds) && soundPeak < lastClapPeak * settings.echoRatio)
            {
                dipLevel = level;
                SoundChecked?.Invoke(new Report(Verdict.Echo, soundPeak, SoundAverage(), length, Seconds(gapSamples)));
                return false;
            }

            lastClapStart = soundStart;
            lastClapPeak = soundPeak;
            afterClap = true;
            dipLevel = level;
            peak = soundPeak;
            LastClapAverage = SoundAverage();
            SoundChecked?.Invoke(new Report(Verdict.Clap, soundPeak, LastClapAverage, length, Seconds(gapSamples)));
            return true;
        }

        /// <summary>lowCutHz가 바뀌면 필터 다시 계산. 플레이 중 인스펙터 조절 반영.</summary>
        void UpdateFilter()
        {
            float hz = settings.lowCutHz;
            if (hz == filterHz) return;
            filterHz = hz;
            filterOn = hz > 0f && hz < sampleRate * 0.45f;
            if (!filterOn) return;

            // 2차 버터워스 하이패스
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
