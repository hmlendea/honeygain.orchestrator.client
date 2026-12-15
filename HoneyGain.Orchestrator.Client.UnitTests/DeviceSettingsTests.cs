using HoneyGain.Orchestrator.Client.Service;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.UnitTests
{
    /// <summary>
    /// Verifies device settings validation.
    /// </summary>
    [TestFixture]
    public sealed class DeviceSettingsTests
    {
        [Test]
        public void GivenDefaultSettings_WhenValidating_ThenNoExceptionIsThrown()
            => Assert.That(() => new DeviceSettings().Validate(), Throws.Nothing);

        [Test]
        public void GivenANonPositiveRetryInterval_WhenValidating_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => new DeviceSettings { RetryIntervalMinutes = 0 }.Validate(),
                Throws.ArgumentException);

        [TestCase(0)]
        [TestCase(101)]
        public void GivenAnOutOfRangeBatteryLevelLimit_WhenValidating_ThenAnArgumentExceptionIsThrown(int batteryLevelLimit)
            => Assert.That(
                () => new DeviceSettings { BatteryLevelLimit = batteryLevelLimit }.Validate(),
                Throws.ArgumentException);

        [TestCase(1)]
        [TestCase(100)]
        public void GivenABoundaryBatteryLevelLimit_WhenValidating_ThenNoExceptionIsThrown(int batteryLevelLimit)
            => Assert.That(
                () => new DeviceSettings { BatteryLevelLimit = batteryLevelLimit }.Validate(),
                Throws.Nothing);

        [Test]
        public void GivenABlankWifiSsid_WhenValidating_ThenAnArgumentExceptionIsThrown()
            => Assert.That(
                () => new DeviceSettings { WifiSsidBlacklist = [""] }.Validate(),
                Throws.ArgumentException);
    }
}
