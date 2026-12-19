using NUnit.Framework;

namespace CurtainCall.Clap.Tests
{
    /// <summary>소리 크기에 따라 켜지는 막대 개수 확인. 막대 10개, 청록 5개 기준.</summary>
    public class MicMeterUITests
    {
        static int Bars(float level, float threshold) =>
            MicMeterUI.HeightToBars(MicMeterUI.LevelToHeight(level, threshold, 0.5f), 10, 5);

        [TestCase(0f, 0)]
        [TestCase(0.001f, 0)]
        [TestCase(0.10f, 4)]
        [TestCase(0.15f, 6)]
        [TestCase(0.30f, 7)]
        [TestCase(1f, 10)]
        public void Bars_DefaultThreshold(float level, int expected)
        {
            Assert.AreEqual(expected, Bars(level, 0.15f));
        }

        // 캘리브레이션이나 감도로 기준값이 달라져도 첫 금색 막대가 기준값 위치
        [TestCase(0.02f)]
        [TestCase(0.07f)]
        [TestCase(0.15f)]
        [TestCase(0.4f)]
        [TestCase(0.9f)]
        public void Bars_GoldStartsExactlyAtThreshold(float threshold)
        {
            Assert.LessOrEqual(Bars(threshold * 0.999f, threshold), 5);
            Assert.GreaterOrEqual(Bars(threshold, threshold), 6);
        }

        [TestCase(0f, 0)]
        [TestCase(0.01f, 1)]
        [TestCase(0.5f, 5)]
        [TestCase(0.95f, 10)]
        [TestCase(1f, 10)]
        public void HoldToBars_FollowsHoldTime(float ratio, int expected)
        {
            Assert.AreEqual(expected, MicMeterUI.HoldToBars(ratio, 10));
        }

        [Test]
        public void Bars_NeverDecreaseAsSoundGetsLouder()
        {
            int previous = 0;
            for (float level = 0f; level <= 1f; level += 0.005f)
            {
                int bars = Bars(level, 0.15f);
                Assert.GreaterOrEqual(bars, previous);
                previous = bars;
            }
        }
    }
}
