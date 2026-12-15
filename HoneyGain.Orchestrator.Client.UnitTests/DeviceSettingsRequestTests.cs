using HoneyGain.Orchestrator.Client.Service;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.UnitTests
{
    /// <summary>
    /// Verifies device settings request validation.
    /// </summary>
    [TestFixture]
    public sealed class DeviceSettingsRequestTests
    {
        [Test]
        public void GivenAnEmptyRequest_WhenValidating_ThenNoExceptionIsThrown()
            => Assert.That(() => new DeviceSettingsRequest().Validate(), Throws.Nothing);

        [Test]
        public void GivenANonPositiveRetryInterval_WhenValidating_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => new DeviceSettingsRequest { RetryIntervalMinutes = 0 }.Validate(),
                Throws.ArgumentException);

        [TestCase(0)]
        [TestCase(101)]
        public void GivenAnOutOfRangeBatteryLevelLimit_WhenValidating_ThenAnArgumentExceptionIsThrown(int batteryLevelLimit)
            => Assert.That(
                () => new DeviceSettingsRequest { BatteryLevelLimit = batteryLevelLimit }.Validate(),
                Throws.ArgumentException);

        [Test]
        public void GivenABlankWifiSsid_WhenValidating_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => new DeviceSettingsRequest { WifiSsidBlacklist = [""] }.Validate(),
                Throws.ArgumentException);
    }
}
