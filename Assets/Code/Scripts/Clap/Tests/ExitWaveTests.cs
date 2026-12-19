using NUnit.Framework;
using UnityEngine;

namespace CurtainCall.Clap.Tests
{
    /// <summary>출구 파동의 표시 위치 확인. 카메라 중심 (10, 20), 화면 절반 크기 (8, 5).</summary>
    public class ExitWaveTests
    {
        static void AssertShownAt(float x, float y, float expectedX, float expectedY)
        {
            Vector2 shown = ExitWave.ClampToScreen(new Vector2(x, y), new Vector2(10f, 20f), new Vector2(8f, 5f));
            Assert.AreEqual(expectedX, shown.x, 0.001f);
            Assert.AreEqual(expectedY, shown.y, 0.001f);
        }

        [TestCase(10f, 20f)]
        [TestCase(17f, 16f)]
        public void ClampToScreen_OnScreen_StaysAtExit(float x, float y) => AssertShownAt(x, y, x, y);

        [TestCase(50f, 22f, 18f, 22f)]
        [TestCase(-50f, 22f, 2f, 22f)]
        [TestCase(12f, 90f, 12f, 25f)]
        [TestCase(12f, -90f, 12f, 15f)]
        public void ClampToScreen_OffOneSide_IsOnEdge(float x, float y, float expectedX, float expectedY) =>
            AssertShownAt(x, y, expectedX, expectedY);

        [TestCase(50f, 90f, 18f, 25f)]
        [TestCase(-50f, 90f, 2f, 25f)]
        [TestCase(50f, -90f, 18f, 15f)]
        [TestCase(-50f, -90f, 2f, 15f)]
        public void ClampToScreen_OffTwoSides_IsOnCorner(float x, float y, float expectedX, float expectedY) =>
            AssertShownAt(x, y, expectedX, expectedY);
    }
}
