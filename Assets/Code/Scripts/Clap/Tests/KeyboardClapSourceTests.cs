using NUnit.Framework;

namespace CurtainCall.Clap.Tests
{
    /// <summary>Space 누른 시간 → 세기 변환 확인.</summary>
    public class KeyboardClapSourceTests
    {
        [TestCase(0f, 0.1f)]     // 톡 누름 → 최소 세기
        [TestCase(1f, 0.55f)]    // 절반 → 중간
        [TestCase(2f, 1f)]       // 최대 시간 → 1.0
        [TestCase(5f, 1f)]       // 더 눌러도 1.0
        public void HoldToStrength_GrowsWithHoldTime(float held, float expected)
        {
            Assert.AreEqual(expected, KeyboardClapSource.HoldToStrength(held, 2f), 1e-4f);
        }

        [Test]
        public void HoldToStrength_LongerHold_IsStronger()
        {
            float a = KeyboardClapSource.HoldToStrength(0.5f, 2f);
            float b = KeyboardClapSource.HoldToStrength(1.5f, 2f);
            Assert.Less(a, b);
        }
    }
}
