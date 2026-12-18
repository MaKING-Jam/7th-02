using System;

namespace CurtainCall.Clap.Tests
{
    /// <summary>테스트용 가짜 소리 만들기. 44.1kHz, 작은 잡음 위에 박수나 말소리를 얹음.</summary>
    sealed class Signal
    {
        public const int Rate = 44100;

        public static int S(double seconds) => (int)Math.Round(seconds * Rate);

        public readonly float[] Data;
        readonly Random random = new Random(1234);

        public Signal(double seconds, float noiseAmplitude = 0.01f)
        {
            Data = new float[S(seconds)];
            for (int i = 0; i < Data.Length; i++)
                Data[i] = (float)((random.NextDouble() * 2 - 1) * noiseAmplitude);
        }

        /// <summary>박수 소리: 순간 크게 났다가 빠르게 작아지는 소리.</summary>
        public Signal Clap(double at, float amplitude, double decaySeconds = 0.008)
        {
            int start = S(at);
            int length = S(decaySeconds * 8);
            for (int i = 0; i < length && start + i < Data.Length; i++)
            {
                double envelope = amplitude * Math.Exp(-i / (decaySeconds * Rate));
                Data[start + i] += (float)((random.NextDouble() * 2 - 1) * envelope);
            }
            // 최대 크기를 amplitude로 딱 맞추기 위해 첫 샘플 지정
            Data[start] = amplitude;
            return this;
        }

        /// <summary>울림이 있는 방의 박수: 짧은 박수 + 0.1초 넘게 남는 울림.</summary>
        public Signal ClapInRoom(double at, float amplitude) =>
            Clap(at, amplitude * 0.6f, decaySeconds: 0.1).Clap(at, amplitude);

        /// <summary>마이크 음량이 커서 소리가 잘리는 상황: limit보다 큰 값은 limit으로 자름.</summary>
        public Signal Clip(float limit)
        {
            for (int i = 0; i < Data.Length; i++)
                Data[i] = Math.Max(-limit, Math.Min(limit, Data[i]));
            return this;
        }

        /// <summary>말소리 흉내: 일정 시간 계속 이어지는 소리.</summary>
        public Signal Tone(double at, double seconds, float amplitude, double frequency = 180)
        {
            int start = S(at);
            int length = S(seconds);
            int ramp = S(0.012);
            for (int i = 0; i < length && start + i < Data.Length; i++)
            {
                double envelope = amplitude * Math.Min(1.0, Math.Min((double)i / ramp, (double)(length - i) / ramp));
                Data[start + i] += (float)(envelope * Math.Sin(2 * Math.PI * frequency * i / Rate));
            }
            return this;
        }
    }
}
