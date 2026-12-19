using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace CurtainCall.Clap.Tests
{
    /// <summary>가짜 소리를 만들어 박수 판단이 맞는지 확인. (Window > General > Test Runner > EditMode)</summary>
    public class ClapAnalyzerTests
    {
        const int Rate = Signal.Rate;

        static int S(double seconds) => Signal.S(seconds);

        /// <summary>판단 규칙만 보는 테스트용 설정. 기본값이 바뀌어도 테스트가 흔들리지 않게 고정, 낮은 소리 거르기는 끔.</summary>
        static ClapAnalyzerSettings Plain(float threshold = 0.25f, float softClapAverage = 0.04f, float loudClapAverage = 0.13f) =>
            new ClapAnalyzerSettings
            {
                lowCutHz = 0f,
                threshold = threshold,
                softClapAverage = softClapAverage,
                loudClapAverage = loudClapAverage,
            };

        static ClapAnalyzer NewAnalyzer(ClapAnalyzerSettings settings = null) =>
            new ClapAnalyzer(settings ?? Plain(), Rate);

        /// <summary>chunkSize개씩 나눠 넣고, 박수로 인정된 시각(초) 목록을 돌려줌.</summary>
        static List<double> Run(ClapAnalyzer analyzer, float[] data, int chunkSize)
        {
            var hits = new List<double>();
            for (int pos = 0; pos < data.Length; pos += chunkSize)
            {
                int count = Math.Min(chunkSize, data.Length - pos);
                if (analyzer.Process(data, pos, count, out _))
                    hits.Add((double)(pos + count) / Rate);
            }
            return hits;
        }

        // ---------- 테스트 ----------

        [Test]
        public void TenClaps_AllDetected_WithinLatencyBudget()
        {
            var signal = new Signal(6.0);
            var clapTimes = new List<double>();
            for (int i = 0; i < 10; i++)
            {
                double t = 0.3 + i * 0.5;
                clapTimes.Add(t);
                signal.Clap(t, 0.8f);
            }

            var hits = Run(NewAnalyzer(), signal.Data, 256);

            Assert.AreEqual(10, hits.Count);
            for (int i = 0; i < 10; i++)
            {
                double latency = hits[i] - clapTimes[i];
                Assert.That(latency, Is.InRange(0.0, 0.1), $"clap {i} latency {latency * 1000:0}ms");
            }
        }

        [Test]
        public void SustainedSound_IsRejected()
        {
            var signal = new Signal(3.0)
                .Tone(0.2, 0.3, 0.5f)
                .Tone(1.0, 0.5, 0.8f)
                .Tone(2.0, 0.15, 0.4f);

            Assert.AreEqual(0, Run(NewAnalyzer(), signal.Data, 256).Count);
        }

        [Test]
        public void ContinuousSyllables_AreRejected()
        {
            var signal = new Signal(4.0);
            for (int i = 0; i < 15; i++)
                signal.Tone(0.1 + i * 0.22, 0.15, 0.4f + 0.03f * (i % 4), 150 + 20 * (i % 3));

            Assert.AreEqual(0, Run(NewAnalyzer(), signal.Data, 256).Count);
        }

        [Test]
        public void DoubleClapWithin100ms_CountsOnce()
        {
            var signal = new Signal(1.0).Clap(0.2, 0.8f).Clap(0.27, 0.8f);

            Assert.AreEqual(1, Run(NewAnalyzer(), signal.Data, 256).Count);
        }

        [Test]
        public void RapidClaps_AllCounted()
        {
            // 게이지 채우기 연타: 1초에 약 7번
            var signal = new Signal(2.0);
            for (int i = 0; i < 10; i++) signal.Clap(0.2 + i * 0.14, 0.7f);

            Assert.AreEqual(10, Run(NewAnalyzer(), signal.Data, 256).Count);
        }

        [Test]
        public void RapidClapsInRoom_AllCounted()
        {
            // 울림이 다 줄기 전에 다음 박수
            var signal = new Signal(2.0);
            for (int i = 0; i < 10; i++) signal.ClapInRoom(0.2 + i * 0.14, 0.9f);

            Assert.AreEqual(10, Run(NewAnalyzer(), signal.Data, 256).Count);
        }

        [Test]
        public void ClapInRoom_CountsOnce()
        {
            var signal = new Signal(1.5).ClapInRoom(0.2, 0.9f);

            Assert.AreEqual(1, Run(NewAnalyzer(), signal.Data, 256).Count);
        }

        [Test]
        public void EchoAfterClap_IsIgnored()
        {
            // 큰 박수 뒤 0.15초에 절반보다 작은 소리 (방 울림)
            var analyzer = NewAnalyzer();
            var verdicts = new List<ClapAnalyzer.Verdict>();
            analyzer.SoundChecked += r => verdicts.Add(r.Verdict);
            var signal = new Signal(1.0).Clap(0.2, 0.9f).Clap(0.35, 0.3f);

            Assert.AreEqual(1, Run(analyzer, signal.Data, 256).Count);
            Assert.AreEqual((int)ClapAnalyzer.Verdict.Echo, (int)verdicts[1]);
        }

        [Test]
        public void SofterClapAfterEchoGuard_Counts()
        {
            var signal = new Signal(1.0).Clap(0.2, 0.9f).Clap(0.5, 0.3f);

            Assert.AreEqual(2, Run(NewAnalyzer(), signal.Data, 256).Count);
        }

        [Test]
        public void QuietNoise_NoClap()
        {
            var signal = new Signal(3.0, noiseAmplitude: 0.08f);

            Assert.AreEqual(0, Run(NewAnalyzer(), signal.Data, 256).Count);
        }

        [Test]
        public void ClapBelowThreshold_NotDetected()
        {
            var signal = new Signal(1.0).Clap(0.3, 0.2f);

            Assert.AreEqual(0, Run(NewAnalyzer(), signal.Data, 256).Count);
        }

        [TestCase(64)]
        [TestCase(735)]
        [TestCase(1024)]
        [TestCase(4410)]
        public void ChunkSize_DoesNotChangeResult(int chunkSize)
        {
            var signal = new Signal(4.0);
            for (int i = 0; i < 6; i++) signal.Clap(0.3 + i * 0.6, 0.7f);
            signal.Tone(3.8, 0.15, 0.5f);

            Assert.AreEqual(6, Run(NewAnalyzer(), signal.Data, chunkSize).Count);
        }

        [TestCase(60)]
        [TestCase(40)]
        [TestCase(30)]
        [TestCase(20)]
        [TestCase(10)]
        public void SlowFrames_AllClapsDetected(int fps)
        {
            // 프레임마다 최근 ReadSize개만 읽고 넘친 앞부분은 건너뜀 (MicrophoneStream과 같은 방식)
            var signal = new Signal(6.0);
            for (int i = 0; i < 10; i++) signal.Clap(0.3 + i * 0.53, 0.8f);
            var analyzer = NewAnalyzer();
            int frame = Rate / fps;
            int claps = 0;
            for (int pos = 0; pos + frame <= signal.Data.Length; pos += frame)
            {
                int dropped = Math.Max(0, frame - MicrophoneStream.ReadSize);
                analyzer.Skip(dropped);
                if (analyzer.Process(signal.Data, pos + dropped, frame - dropped, out _)) claps++;
            }

            Assert.AreEqual(10, claps);
        }

        [Test]
        public void Skip_AdvancesTime_ForRefractory()
        {
            var clap = new Signal(0.05).Clap(0.0, 0.8f).Data;

            var shortGap = NewAnalyzer();
            Assert.AreEqual(1, Run(shortGap, clap, 256).Count);
            shortGap.Skip(S(0.01));
            Assert.AreEqual(0, Run(shortGap, clap, 256).Count, "100ms 안의 두 번째 박수는 무시돼야 함");

            var longGap = NewAnalyzer();
            Assert.AreEqual(1, Run(longGap, clap, 256).Count);
            longGap.Skip(S(0.3));
            Assert.AreEqual(1, Run(longGap, clap, 256).Count, "Skip한 시간도 경과 시간에 포함돼야 함");
        }

        [Test]
        public void ThresholdChange_AppliesImmediately()
        {
            var settings = Plain();
            var analyzer = NewAnalyzer(settings);
            var clap = new Signal(0.4).Clap(0.05, 0.5f).Data;

            settings.threshold = 0.6f;
            Assert.AreEqual(0, Run(analyzer, clap, 256).Count);

            settings.threshold = 0.3f;
            Assert.AreEqual(1, Run(analyzer, clap, 256).Count);
        }

        /// <summary>박수 하나를 넣고 인정된 박수의 평균 크기를 돌려줌. 인정 안 되면 -1.</summary>
        static float ClapAverage(ClapAnalyzerSettings settings, float[] data, int chunkSize = 256)
        {
            var analyzer = NewAnalyzer(settings);
            float average = -1f;
            for (int pos = 0; pos < data.Length; pos += chunkSize)
            {
                int count = Math.Min(chunkSize, data.Length - pos);
                if (analyzer.Process(data, pos, count, out _)) average = analyzer.LastClapAverage;
            }
            return average;
        }

        [Test]
        public void Strength_FollowsClapLoudness()
        {
            var settings = Plain(threshold: 0.1f, softClapAverage: 0.03f, loudClapAverage: 0.2f);
            var analyzer = NewAnalyzer(settings);
            float Detect(float amplitude) =>
                analyzer.AverageToStrength(ClapAverage(settings, new Signal(0.3).Clap(0.05, amplitude).Data));

            float soft = Detect(0.15f);
            float medium = Detect(0.35f);
            float loud = Detect(0.9f);

            Assert.That(soft, Is.GreaterThanOrEqualTo(ClapAnalyzer.MinStrength));
            Assert.That(medium, Is.GreaterThan(soft));
            Assert.That(loud, Is.GreaterThan(medium));
            Assert.That(loud, Is.EqualTo(1f));
        }

        [Test]
        public void Strength_DiffersEvenWhenMicClips()
        {
            // 마이크 음량이 커서 1.0에서 잘리는 상황: 두 박수의 최대 크기는 둘 다 1.0
            var settings = Plain(threshold: 0.3f, softClapAverage: 0.1f, loudClapAverage: 0.8f);
            var gentle = new Signal(0.3).Clap(0.05, 2f).Clip(1f).Data;
            var hard = new Signal(0.3).Clap(0.05, 6f).Clip(1f).Data;

            float gentleAverage = ClapAverage(settings, gentle);
            float hardAverage = ClapAverage(settings, hard);

            Assert.That(gentleAverage, Is.GreaterThan(0f));
            Assert.That(hardAverage, Is.GreaterThan(gentleAverage * 1.3f), "세게 친 박수는 잘려도 평균 크기가 커야 함");
            var analyzer = NewAnalyzer(settings);
            Assert.That(analyzer.AverageToStrength(hardAverage), Is.GreaterThan(analyzer.AverageToStrength(gentleAverage)));
        }

        [TestCase(64)]
        [TestCase(735)]
        [TestCase(4410)]
        public void Average_SameForAnyChunkSize(int chunkSize)
        {
            var data = new Signal(0.3).Clap(0.05, 0.6f).Data;

            Assert.AreEqual(ClapAverage(Plain(), data, 256), ClapAverage(Plain(), data, chunkSize), 1e-6f);
        }

        [Test]
        public void AverageToStrength_MapsSoftToMinAndLoudToOne()
        {
            var analyzer = NewAnalyzer(Plain(softClapAverage: 0.1f, loudClapAverage: 0.8f));

            Assert.That(analyzer.AverageToStrength(0.05f), Is.EqualTo(ClapAnalyzer.MinStrength));
            Assert.That(analyzer.AverageToStrength(0.1f), Is.EqualTo(ClapAnalyzer.MinStrength).Within(1e-5));
            Assert.That(analyzer.AverageToStrength(0.8f), Is.EqualTo(1f).Within(1e-5));
            Assert.That(analyzer.AverageToStrength(1f), Is.EqualTo(1f));
            // 두 평균 크기의 비율상 딱 중간이면 세기도 중간(0.55)
            float mid = (float)Math.Sqrt(0.1 * 0.8);
            Assert.That(analyzer.AverageToStrength(mid), Is.EqualTo(0.55f).Within(1e-3));
        }

        [Test]
        public void NoiseFloor_TracksAmbientLevel()
        {
            var analyzer = NewAnalyzer();
            Run(analyzer, new Signal(3.0, noiseAmplitude: 0.05f).Data, 512);

            Assert.That(analyzer.NoiseFloor, Is.InRange(0.03f, 0.06f));
            Assert.That(analyzer.CurrentLevel, Is.InRange(0.03f, 0.06f));
        }

        // ---------- 낮은 소리 거르기 ----------

        [Test]
        public void LowCut_IgnoresShortLowSound_ButKeepsClap()
        {
            // 짧고 큰 낮은 소리(60ms, 200Hz, "아!" 같은 짧은 말소리) + 그보다 작은 박수
            var signal = new Signal(1.5).Tone(0.2, 0.06, 0.6f, 200).Clap(1.0, 0.4f);

            var withoutLowCut = Run(NewAnalyzer(Plain(threshold: 0.2f)), signal.Data, 256);
            Assert.AreEqual(2, withoutLowCut.Count, "거르기 없이는 짧은 말소리도 박수로 잡힘 (문제 상황 재현)");

            var lowCut = Plain(threshold: 0.2f);
            lowCut.lowCutHz = 1500f;
            var hits = Run(NewAnalyzer(lowCut), signal.Data, 256);
            Assert.AreEqual(1, hits.Count, "거르면 박수만 남아야 함");
            Assert.That(hits[0], Is.InRange(1.0, 1.1));
        }

        [Test]
        public void LowCut_KeepsAllClaps()
        {
            var signal = new Signal(6.0);
            for (int i = 0; i < 10; i++) signal.Clap(0.3 + i * 0.5, 0.5f);
            var settings = Plain(threshold: 0.2f);
            settings.lowCutHz = 1500f;

            Assert.AreEqual(10, Run(NewAnalyzer(settings), signal.Data, 256).Count);
        }

        [Test]
        public void RawLevel_IsBeforeLowCut()
        {
            var settings = Plain();
            settings.lowCutHz = 1500f;
            var analyzer = NewAnalyzer(settings);
            Run(analyzer, new Signal(0.5, 0f).Tone(0.0, 0.5, 0.5f, 200).Data, 1024);

            Assert.That(analyzer.RawLevel, Is.InRange(0.45f, 0.51f));
            Assert.That(analyzer.CurrentLevel, Is.InRange(0f, 0.05f));
        }

        [Test]
        public void Reports_ExplainEachLoudSound()
        {
            var analyzer = NewAnalyzer();
            var verdicts = new List<ClapAnalyzer.Verdict>();
            analyzer.SoundChecked += r => verdicts.Add(r.Verdict);

            var signal = new Signal(2.0).Clap(0.2, 0.8f).Clap(0.25, 0.8f).Clap(0.4, 0.3f).Tone(1.0, 0.3, 0.5f);
            Run(analyzer, signal.Data, 256);

            Assert.AreEqual(4, verdicts.Count);
            Assert.AreEqual((int)ClapAnalyzer.Verdict.Clap, (int)verdicts[0]);
            Assert.AreEqual((int)ClapAnalyzer.Verdict.TooSoon, (int)verdicts[1]);
            Assert.AreEqual((int)ClapAnalyzer.Verdict.Echo, (int)verdicts[2]);
            Assert.AreEqual((int)ClapAnalyzer.Verdict.TooLong, (int)verdicts[3]);
        }

        [Test]
        public void ThresholdScale_Above1_IgnoresSmallerClaps()
        {
            var settings = Plain(threshold: 0.2f);
            settings.thresholdScale = 2f; // 실제 기준값 0.4
            var signal = new Signal(1.0).Clap(0.3, 0.3f);

            Assert.AreEqual(0, Run(NewAnalyzer(settings), signal.Data, 256).Count);
        }

        [Test]
        public void ThresholdScale_Below1_CatchesSmallerClaps()
        {
            var settings = Plain(threshold: 0.4f);
            settings.thresholdScale = 0.5f; // 실제 기준값 0.2
            var signal = new Signal(1.0).Clap(0.3, 0.3f);

            Assert.AreEqual(1, Run(NewAnalyzer(settings), signal.Data, 256).Count);
        }
    }
}
