using HoneyGain.Orchestrator.Client.Configuration;
using HoneyGain.Orchestrator.Client.IntegrationTests.TestUtilities;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.IntegrationTests.Configuration
{
    /// <summary>
    /// Exercises JSON settings persistence against the real file system.
    /// </summary>
    [TestFixture]
    public sealed class JsonSettingsStoreIntegrationTests
    {
        private TemporaryDirectory directory = null!;
        private OrchestratorSettings defaults = null!;
        private JsonSettingsStore store = null!;

        [SetUp]
        public void SetUp()
        {
            directory = new TemporaryDirectory();
            defaults = new OrchestratorSettings
            {
                ApiKey = "dummy-api-key",
                DeviceName = "honey-gain-box",
                Url = "https://example.com"
            };
            store = new JsonSettingsStore(directory.Path, defaults);
        }

        [TearDown]
        public void TearDown() => directory.Dispose();

        [Test]
        public void GivenNoSettingsFile_WhenLoading_ThenTheDefaultsAreReturnedAsACopy()
        {
            OrchestratorSettings loaded = store.Load();
            loaded.DeviceName = "changed-device";

            Assert.Multiple(() =>
            {
                Assert.That(loaded.DeviceName, Is.EqualTo("changed-device"));
                Assert.That(defaults.DeviceName, Is.EqualTo("honey-gain-box"));
            });
        }

        [Test]
        public void GivenPersistedSettings_WhenSavingAndLoading_ThenTheValuesRoundTrip()
        {
            string filePath = store.FilePath;

            store.Save(new OrchestratorSettings
            {
                ApiKey = "another-api-key",
                DeviceName = "another-device",
                Url = "https://another.example.com"
            });

            OrchestratorSettings loaded = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(System.IO.File.Exists(filePath), Is.True);
                Assert.That(loaded.ApiKey, Is.EqualTo("another-api-key"));
                Assert.That(loaded.DeviceName, Is.EqualTo("another-device"));
                Assert.That(loaded.Url, Is.EqualTo("https://another.example.com"));
            });
        }

        [Test]
        public void GivenAMalformedSettingsFile_WhenLoading_ThenTheDefaultsApply()
        {
            System.IO.File.WriteAllText(store.FilePath, "{ not json");

            OrchestratorSettings loaded = store.Load();

            Assert.That(loaded.DeviceName, Is.EqualTo("honey-gain-box"));
        }
    }
}