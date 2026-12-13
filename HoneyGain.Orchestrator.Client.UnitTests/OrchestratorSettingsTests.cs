using HoneyGain.Orchestrator.Client.Configuration;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.UnitTests
{
    /// <summary>
    /// Verifies orchestrator settings validation.
    /// </summary>
    [TestFixture]
    public sealed class OrchestratorSettingsTests
    {
        [Test]
        public void GivenHttpsSettings_WhenValidating_ThenNoExceptionIsThrown()
            => Assert.That(() => new OrchestratorSettings
            {
                ApiKey = "dummy-api-key",
                DeviceName = "honey-gain-box",
                Url = "https://example.com"
            }.Validate(), Throws.Nothing);

        [TestCase("")]
        [TestCase("http://example.com")]
        public void GivenAnInvalidUrl_WhenValidating_ThenAnArgumentExceptionIsThrown(string url)
            => Assert.That(() => new OrchestratorSettings
            {
                ApiKey = "dummy-api-key",
                DeviceName = "honey-gain-box",
                Url = url
            }.Validate(), Throws.ArgumentException);
    }
}
