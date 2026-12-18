using System;
using System.Collections.Generic;
using NUnit.Framework;
using Step = CurtainCall.Clap.CalibrationSession.Step;

namespace CurtainCall.Clap.Tests
{
    /// <summary>캘리브레이션 진행과 결과 계산 확인. 가짜 소리: 0~3초 소음, 이후 작은 박수 3번, 큰 박수 3번.</summary>
    public class CalibrationTests
    {
        const int Rate = Signal.Rate;

        // 판단 규칙만 보도록 낮은 소리 거르기는 끔
        static ClapAnalyzerSettings Plain() => new ClapAnalyzerSettings { lowCutHz = 0f };

        static CalibrationSession NewSession() => new CalibrationSession(Plain(), Rate);

        static void Feed(CalibrationSession session, float[] data, int chunk = 735)
        {
            for (int pos = 0; pos < data.Length; pos += chunk)
                session.Feed(data, pos, Math.Min(chunk, data.Length - pos));
        }

        /// <summary>소음 3초 → 작은 박수 3번 → 큰 박수 3번.</summary>
        static Signal Standard(float soft = 0.15f, float loud = 0.6f, double seconds = 7.0)
        {
            return new Signal(seconds)
                .Clap(3.5, soft).Clap(4.0, soft).Clap(4.5, soft)
                .Clap(5.0, loud).Clap(5.5, loud).Clap(6.0, loud);
        }

        static void AssertNear(float expected, float actual, float tolerance) =>
            Assert.That(actual, Is.InRange(expected - tolerance, expected + tolerance));

        // ---------- 진행 ----------

        [Test]
        public void SoftThenLoudClaps_FinishWithMatchingValues()
        {
            var session = NewSession();
            Feed(session, Standard().Data);

            Assert.AreEqual((int)Step.Done, (int)session.CurrentStep);
            AssertNear(0.01f, session.NoiseFloor, 0.002f);
            AssertNear(0.15f * 0.7f, session.Result.Threshold, 0.01f);   // 작은 박수 × 0.7
            AssertNear(0.6f, session.Result.LoudMedian, 0.03f);          // 큰 박수 크기
            AssertNear((float)Math.Pow(4, 0.7), session.Result.LoudAverage / session.Result.SoftAverage, 0.35f); // 작은 박수에서 큰 박수(4배)까지 70% 지점
            Assert.That(session.Result.SoftAverage, Is.InRange(0.02f, 0.06f));
            Assert.That(session.Result.Threshold, Is.GreaterThan(session.NoiseFloor * 2f));
        }

        [Test]
        public void AfterDone_TestClapReportsStrength()
        {
            var session = NewSession();
            var heard = new List<float>();
            session.TestClapHeard += heard.Add;

            Feed(session, Standard(seconds: 8.0).Clap(7.0, 0.3f).Data);

            Assert.AreEqual(1, heard.Count);
            Assert.That(heard[0], Is.InRange(0.2, 0.9)); // 작은 박수(0.15)와 큰 박수(0.6) 사이
        }

        [Test]
        public void OneOddClap_DoesNotShiftResult()
        {
            var session = NewSession();
            var signal = new Signal(7.0)
                .Clap(3.5, 0.15f).Clap(4.0, 0.45f).Clap(4.5, 0.15f)   // 가운데 하나가 튐
                .Clap(5.0, 0.6f).Clap(5.5, 0.6f).Clap(6.0, 0.6f);
            Feed(session, signal.Data);

            Assert.AreEqual((int)Step.Done, (int)session.CurrentStep);
            AssertNear(0.15f * 0.7f, session.Result.Threshold, 0.01f);
        }

        [Test]
        public void SimilarSoftAndLoud_AsksAboutNarrowRange()
        {
            var session = NewSession();
            Feed(session, Standard(soft: 0.3f, loud: 0.33f).Data);

            Assert.AreEqual((int)Step.RangeTooNarrow, (int)session.CurrentStep);

            session.AcceptNarrowRange();
            Assert.AreEqual((int)Step.Done, (int)session.CurrentStep);
            AssertNear(session.Result.SoftAverage * 2f, session.Result.LoudAverage, 1e-5f); // 작은 박수 평균 크기 × 2
        }

        [Test]
        public void NoClaps_TimesOut()
        {
            var session = NewSession();
            Feed(session, new Signal(14.0).Data);

            Assert.AreEqual((int)Step.ClapTimeout, (int)session.CurrentStep);
            Assert.AreEqual((int)Step.SoftClaps, (int)session.TimedOutStep);
        }

        [Test]
        public void VeryLoudRoom_IsTooNoisy()
        {
            var session = NewSession();
            Feed(session, new Signal(4.0, noiseAmplitude: 0.35f).Data);

            Assert.AreEqual((int)Step.TooNoisy, (int)session.CurrentStep);
        }

        [Test]
        public void ClapDuringNoiseCheck_BarelyMovesNoiseFloor()
        {
            var session = NewSession();
            Feed(session, new Signal(3.5).Clap(1.5, 0.8f).Data);

            Assert.That(session.NoiseFloor, Is.InRange(0.0, 0.02));
        }

        [Test]
        public void TwoClapsWithin100ms_CountOnce()
        {
            var session = NewSession();
            Feed(session, new Signal(5.0).Clap(3.5, 0.15f).Clap(3.56, 0.15f).Data);

            Assert.AreEqual(1, session.SoftClaps.Count);
        }

        [TestCase(64)]
        [TestCase(1024)]
        [TestCase(4410)]
        public void ChunkSize_DoesNotChangeResult(int chunk)
        {
            var reference = NewSession();
            Feed(reference, Standard().Data, 735);

            var session = NewSession();
            Feed(session, Standard().Data, chunk);

            Assert.AreEqual((int)Step.Done, (int)session.CurrentStep);
            Assert.AreEqual(reference.Result.Threshold, session.Result.Threshold, 1e-6f);
            Assert.AreEqual(reference.Result.SoftAverage, session.Result.SoftAverage, 1e-6f);
            Assert.AreEqual(reference.Result.LoudAverage, session.Result.LoudAverage, 1e-6f);
            Assert.AreEqual(reference.NoiseFloor, session.NoiseFloor, 1e-6f);
        }

        // ---------- 시끄러운 곳 ----------

        /// <summary>0.2초마다 짧게 튀는 잡음(키보드 소리 흉내)을 깐 소리.</summary>
        static Signal WithClicks(Signal signal, double seconds, float clickAmplitude)
        {
            for (double t = 0.15; t < seconds; t += 0.2)
                signal.Clap(t, clickAmplitude, decaySeconds: 0.002);
            return signal;
        }

        [Test]
        public void FrequentClicks_AreNotCountedAsClaps()
        {
            var signal = WithClicks(new Signal(7.0), 7.0, 0.08f)
                .Clap(3.5, 0.25f).Clap(4.0, 0.25f).Clap(4.5, 0.25f)
                .Clap(5.0, 0.7f).Clap(5.5, 0.7f).Clap(6.0, 0.7f);
            var session = NewSession();
            Feed(session, signal.Data);

            Assert.AreEqual((int)Step.Done, (int)session.CurrentStep);
            foreach (var clap in session.SoftClaps)
                Assert.That(clap.Peak, Is.GreaterThan(0.2), "잡음이 작은 박수로 세어짐");
            Assert.That(session.NoisePeak, Is.GreaterThan(0.05));
            Assert.That(session.Result.Threshold, Is.GreaterThan(0.08 * 1.4)); // 튀는 잡음보다 확실히 위
        }

        [Test]
        public void LoudStep_IgnoresSoftClap()
        {
            var signal = new Signal(7.5)
                .Clap(3.5, 0.15f).Clap(4.0, 0.15f).Clap(4.5, 0.15f)
                .Clap(5.0, 0.12f)                                   // 큰 박수 단계의 작은 소리
                .Clap(5.5, 0.6f).Clap(6.0, 0.6f).Clap(6.5, 0.6f);
            var session = NewSession();
            Feed(session, signal.Data);

            Assert.AreEqual((int)Step.Done, (int)session.CurrentStep);
            foreach (var clap in session.LoudClaps)
                Assert.That(clap.Peak, Is.GreaterThan(0.5));
        }

        [Test]
        public void CurrentLevel_IsLoudestInLastFeed()
        {
            var session = NewSession();
            var data = new Signal(0.2).Clap(0.05, 0.6f).Data;   // 앞쪽에 박수, 뒤쪽은 조용
            session.Feed(data, 0, data.Length);

            Assert.That(session.CurrentLevel, Is.GreaterThan(0.5));
        }

        [Test]
        public void NoisierThanSaved_DetectsLouderRoomOrSpikes()
        {
            Assert.IsFalse(CalibrationSession.IsNoisierThanSaved(0.01f, 0.02f, 0.01f, 0.1f));  // 그대로
            Assert.IsTrue(CalibrationSession.IsNoisierThanSaved(0.05f, 0.06f, 0.01f, 0.1f));   // 평소 소음 5배
            Assert.IsTrue(CalibrationSession.IsNoisierThanSaved(0.01f, 0.08f, 0.01f, 0.1f));   // 튀는 소음이 기준값 근처
        }

        // ---------- 결과 계산 ----------

        /// <summary>최대 크기 목록으로 박수 만들기. 평균 크기는 최대 크기 × 0.25 (가짜 박수 소리와 비슷한 비율).</summary>
        static ClapSample[] Claps(params float[] peaks)
        {
            var averages = new float[peaks.Length];
            for (int i = 0; i < peaks.Length; i++) averages[i] = peaks[i] * 0.25f;
            return Claps(peaks, averages);
        }

        static ClapSample[] Claps(float[] peaks, float[] averages)
        {
            var claps = new ClapSample[peaks.Length];
            for (int i = 0; i < peaks.Length; i++) claps[i] = new ClapSample(peaks[i], averages[i]);
            return claps;
        }

        /// <summary>작은 박수 중간값에서 큰 박수 중간값까지 70% 지점 (비율 기준).</summary>
        static float Reach(float softMedian, float loudMedian) =>
            softMedian * (float)Math.Pow(loudMedian / softMedian, CalibrationSession.DefaultLoudReach);

        [Test]
        public void Compute_UnevenSoftClaps_UsesSoftest()
        {
            // 실제 기록: 작은 박수 0.751, 0.303, 0.833 → 가장 작은 0.303도 인식되게
            var r = CalibrationSession.Compute(0.005f, 0.005f,
                Claps(new[] { 0.751f, 0.303f, 0.833f }, new[] { 0.15f, 0.06f, 0.17f }),
                Claps(new[] { 1.221f, 1.384f, 1.674f }, new[] { 0.3f, 0.35f, 0.45f }));
            AssertNear(0.303f * 0.7f, r.Threshold, 1e-4f);
            AssertNear(0.06f, r.SoftAverage, 1e-4f);              // 가장 약한 작은 박수
            AssertNear(Reach(0.15f, 0.35f), r.LoudAverage, 1e-4f);
        }

        [Test]
        public void Compute_ClippedPeaks_RangeFromAverage()
        {
            // 마이크 소리가 잘려 최대 크기는 모두 1.0이어도 평균 크기 차이로 세기 범위를 잡음
            var r = CalibrationSession.Compute(0.005f, 0.005f,
                Claps(new[] { 1f, 1f, 1f }, new[] { 0.1f, 0.12f, 0.1f }),
                Claps(new[] { 1f, 1f, 1f }, new[] { 0.3f, 0.32f, 0.28f }));
            Assert.IsFalse(r.RangeTooNarrow);
            AssertNear(0.1f, r.SoftAverage, 1e-4f);
            AssertNear(Reach(0.1f, 0.3f), r.LoudAverage, 1e-4f);
        }

        [Test]
        public void Compute_SimilarAverage_IsNarrow_WideRangeDoublesSoft()
        {
            var r = CalibrationSession.Compute(0.01f, 0f, Claps(0.3f, 0.3f, 0.3f), Claps(0.33f, 0.33f, 0.33f));
            Assert.IsTrue(r.RangeTooNarrow);

            var wide = CalibrationSession.WithWideRange(r);
            Assert.IsFalse(wide.RangeTooNarrow);
            AssertNear(r.SoftAverage * 2f, wide.LoudAverage, 1e-5f);
            AssertNear(r.Threshold, wide.Threshold, 1e-6f);
        }

        [Test]
        public void Compute_RealLog_LoudClapNeedNotBeFullForce()
        {
            // 실제 기록: 작은 박수 0.057, 0.064, 0.039 / 큰 박수 0.446, 0.594, 0.597 (평균 크기)
            var r = CalibrationSession.Compute(0.01f, 0.013f,
                Claps(new[] { 0.25f, 0.422f, 0.17f }, new[] { 0.057f, 0.064f, 0.039f }),
                Claps(new[] { 1.731f, 1.851f, 1.817f }, new[] { 0.446f, 0.594f, 0.597f }));
            var settings = new ClapAnalyzerSettings { softClapAverage = r.SoftAverage, loudClapAverage = r.LoudAverage };
            var analyzer = new ClapAnalyzer(settings, Rate);

            Assert.That(analyzer.AverageToStrength(0.446f), Is.EqualTo(1f).Within(1e-5), "큰 박수 중 가장 약한 것도 1.0");
            Assert.That(analyzer.AverageToStrength(0.3f), Is.EqualTo(1f).Within(1e-5), "큰 박수의 절반 정도면 1.0");
            Assert.That(analyzer.AverageToStrength(0.057f), Is.InRange(0.15f, 0.4f), "보통 작은 박수는 0.1보다 조금 큼");
        }

        [Test]
        public void Compute_LoudReachOne_UsesLoudMedian()
        {
            var r = CalibrationSession.Compute(0.01f, 0f, Claps(0.1f, 0.1f, 0.1f), Claps(0.5f, 0.5f, 0.5f), loudReach: 1f);
            AssertNear(0.125f, r.LoudAverage, 1e-4f);
        }

        [Test]
        public void Compute_ThresholdAboveNoiseSpikes()
        {
            var r = CalibrationSession.Compute(0.01f, 0.1f, Claps(0.1f, 0.1f, 0.1f), Claps(0.5f, 0.5f, 0.5f));
            AssertNear(0.15f, r.Threshold, 1e-4f); // 튀는 소음 × 1.5
        }

        [Test]
        public void Compute_ThresholdIsSoftClapTimes07()
        {
            var r = CalibrationSession.Compute(0.01f, 0f, Claps(0.1f, 0.1f, 0.1f), Claps(0.5f, 0.5f, 0.5f));
            AssertNear(0.07f, r.Threshold, 1e-4f);
            AssertNear(0.025f, r.SoftAverage, 1e-4f);
            AssertNear(Reach(0.025f, 0.125f), r.LoudAverage, 1e-4f);
            Assert.IsFalse(r.RangeTooNarrow);
        }

        [Test]
        public void Compute_ThresholdAtLeastTwiceNoise()
        {
            var r = CalibrationSession.Compute(0.08f, 0f, Claps(0.1f, 0.1f, 0.1f), Claps(0.5f, 0.5f, 0.5f));
            AssertNear(0.16f, r.Threshold, 1e-4f);
        }

        [Test]
        public void Compute_ThresholdNeverBelowMinimum()
        {
            var r = CalibrationSession.Compute(0f, 0f, Claps(0.01f, 0.01f, 0.01f), Claps(0.05f, 0.05f, 0.05f));
            AssertNear(CalibrationSession.MinThreshold, r.Threshold, 1e-4f);
            Assert.That(r.LoudAverage, Is.GreaterThan(r.SoftAverage));
        }

        [Test]
        public void Compute_UsesMedian()
        {
            var r = CalibrationSession.Compute(0.01f, 0f, Claps(0.1f, 0.9f, 0.1f), Claps(0.5f, 0.5f, 0.05f));
            AssertNear(0.07f, r.Threshold, 1e-4f);
            AssertNear(0.025f, r.SoftAverage, 1e-4f);
            AssertNear(Reach(0.025f, 0.125f), r.LoudAverage, 1e-4f);
        }

        // ---------- 캘리브레이션 필요 여부 ----------

        [Test]
        public void Decide_FollowsTable()
        {
            Assert.AreEqual((int)CalibrationStatus.Unavailable, (int)ClapCalibration.Decide(false, true, "A", "A"));
            Assert.AreEqual((int)CalibrationStatus.Required, (int)ClapCalibration.Decide(true, false, null, "A"));
            Assert.AreEqual((int)CalibrationStatus.Required, (int)ClapCalibration.Decide(true, true, "A", "B"));
            Assert.AreEqual((int)CalibrationStatus.Optional, (int)ClapCalibration.Decide(true, true, "A", "A"));
        }
    }
}
