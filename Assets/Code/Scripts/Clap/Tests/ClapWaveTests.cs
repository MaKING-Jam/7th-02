using NUnit.Framework;

namespace CurtainCall.Clap.Tests
{
    /// <summary>박수 세기에 따른 파동 반경 확인.</summary>
    public class ClapWaveTests
    {
        [TestCase(0.1f, 3f)]
        [TestCase(0.325f, 4f)]
        [TestCase(0.55f, 5f)]
        [TestCase(0.775f, 6.5f)]
        [TestCase(1f, 8f)]
        public void StrengthToCells_Interpolates(float strength, float expected)
        {
            Assert.AreEqual(expected, ClapWave.StrengthToCells(strength, 3f, 5f, 8f), 0.001f);
        }

        [TestCase(0f, 3f)]
        [TestCase(2f, 8f)]
        public void StrengthToCells_OutOfRange_IsClamped(float strength, float expected)
        {
            Assert.AreEqual(expected, ClapWave.StrengthToCells(strength, 3f, 5f, 8f), 0.001f);
        }
    }
}
