using System.Collections.Generic;
using NUnit.Framework;

namespace CurtainCall.Clap.Tests
{
    /// <summary>입력 방식 전환 확인.</summary>
    public class ClapInputTests
    {
        readonly List<bool> changes = new List<bool>();

        [SetUp]
        public void SetUp()
        {
            ClapInput.MicEnabled = false;
            changes.Clear();
            ClapInput.MicEnabledChanged += changes.Add;
        }

        [TearDown]
        public void TearDown()
        {
            ClapInput.MicEnabledChanged -= changes.Add;
            ClapInput.MicEnabled = false;
        }

        [Test]
        public void MicEnabled_Change_RaisesEventOnce()
        {
            ClapInput.MicEnabled = true;
            ClapInput.MicEnabled = true;   // 같은 값은 무시
            ClapInput.MicEnabled = false;

            Assert.AreEqual(2, changes.Count);
            Assert.IsTrue(changes[0]);
            Assert.IsFalse(changes[1]);
        }

        [Test]
        public void MicEnabled_On_ClearsFailReason()
        {
            ClapInput.MicEnabled = true;
            Assert.IsNull(ClapInput.MicFailReason);
        }
    }
}
