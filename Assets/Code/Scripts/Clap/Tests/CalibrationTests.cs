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
            AssertNear(0.6f, session.Result.LoudPeak, 0.03f);            // 큰 박수 크기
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
            AssertNear(0.6f, session.Result.LoudPeak, 0.05f); // 작은 박수 × 2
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
        public void TwoClapsWithin200ms_CountOnce()
        {
            var session = NewSession();
            Feed(session, new Signal(5.0).Clap(3.5, 0.15f).Clap(3.6, 0.15f).Data);

            Assert.AreEqual(1, session.SoftPeaks.Count);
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
            Assert.AreEqual(reference.Result.LoudPeak, session.Result.LoudPeak, 1e-6f);
            Assert.AreEqual(reference.NoiseFloor, session.NoiseFloor, 1e-6f);
        }

        // ---------- 결과 계산 ----------

        [Test]
        public void Compute_ThresholdIsSoftClapTimes07()
        {
            var r = CalibrationSession.Compute(0.01f, new[] { 0.1f, 0.1f, 0.1f }, new[] { 0.5f, 0.5f, 0.5f });
            AssertNear(0.07f, r.Threshold, 1e-4f);
            AssertNear(0.5f, r.LoudPeak, 1e-4f);
            Assert.IsFalse(r.RangeTooNarrow);
        }

        [Test]
        public void Compute_ThresholdAtLeastTwiceNoise()
        {
            var r = CalibrationSession.Compute(0.08f, new[] { 0.1f, 0.1f, 0.1f }, new[] { 0.5f, 0.5f, 0.5f });
            AssertNear(0.16f, r.Threshold, 1e-4f);
        }

        [Test]
        public void Compute_ThresholdNeverBelowMinimum()
        {
            var r = CalibrationSession.Compute(0f, new[] { 0.01f, 0.01f, 0.01f }, new[] { 0.05f, 0.05f, 0.05f });
            AssertNear(CalibrationSession.MinThreshold, r.Threshold, 1e-4f);
            Assert.That(r.LoudPeak, Is.GreaterThanOrEqualTo(r.Threshold * 1.5f - 1e-4f));
        }

        [Test]
        public void Compute_UsesMedian()
        {
            var r = CalibrationSession.Compute(0.01f, new[] { 0.1f, 0.9f, 0.1f }, new[] { 0.5f, 0.5f, 0.05f });
            AssertNear(0.07f, r.Threshold, 1e-4f);
            AssertNear(0.5f, r.LoudPeak, 1e-4f);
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
