using System;
using System.Collections.Generic;

namespace CurtainCall.Clap
{
    /// <summary>
    /// 주변 소음 재기. 박수 판단과 같은 방식(낮은 소리 거른 뒤 약 3ms 구간의 최대값)으로 잼.
    /// 평소 소음 = 잰 값들 중 하위 90% 지점, 튀는 소음 = 상위 1% 지점.
    /// Unity 없이 테스트 가능.
    /// </summary>
    public sealed class NoiseMeter
    {
        public const int BlockSize = 128;
        const float Percentile = 0.9f;
        const float PeakPercentile = 0.99f;

        readonly ClapAnalyzer filter;   // 박수 판단과 같은 필터를 쓰려고 빌려 씀. 박수 판단 결과는 안 씀
        readonly float[] block = new float[BlockSize];
        readonly List<float> levels = new List<float>();
        readonly int sampleRate;
        int blockFill;
        long fedSamples;

        public NoiseMeter(ClapAnalyzerSettings source, int sampleRate)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var settings = source.Clone();
            settings.threshold = float.MaxValue; // 박수 판단이 절대 시작되지 않게 함
            settings.thresholdScale = 1f;
            filter = new ClapAnalyzer(settings, sampleRate);
            this.sampleRate = sampleRate;
        }

        /// <summary>지금까지 잰 시간(초).</summary>
        public float Elapsed => (float)fedSamples / sampleRate;

        /// <summary>마지막 구간의 소리 크기. 레벨 미터용.</summary>
        public float CurrentLevel { get; private set; }

        /// <summary>평소 소음 크기 (하위 90% 지점). 아직 잰 게 없으면 0.</summary>
        public float NoiseFloor => PercentileOf(levels, Percentile);

        /// <summary>
        /// 가끔 튀는 소음 크기 (상위 1% 지점). 키보드, 컵, 말소리 끝처럼 짧게 튀는 소리.
        /// 맨 위 1%는 빼서, 측정 중 한 번 난 큰 소리(기침 한 번 등)에는 덜 휘둘림.
        /// </summary>
        public float NoisePeak => PercentileOf(levels, PeakPercentile);

        public void Feed(float[] samples, int offset, int count)
        {
            int end = offset + count;
            for (int i = offset; i < end; i++)
            {
                block[blockFill++] = samples[i];
                fedSamples++;
                if (blockFill < BlockSize) continue;

                filter.Process(block, 0, BlockSize, out _);
                CurrentLevel = filter.CurrentLevel;
                levels.Add(CurrentLevel);
                blockFill = 0;
            }
        }

        /// <summary>정렬했을 때 p 지점(0~1)의 값.</summary>
        public static float PercentileOf(IReadOnlyList<float> values, float p)
        {
            if (values == null || values.Count == 0) return 0f;
            var sorted = new List<float>(values);
            sorted.Sort();
            int index = (int)Math.Ceiling(p * sorted.Count) - 1;
            return sorted[Math.Max(0, Math.Min(sorted.Count - 1, index))];
        }
    }
}
