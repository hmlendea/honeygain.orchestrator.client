using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.Orchestrator.Client.Configuration;
using HoneyGain.Orchestrator.Client.Service;

using NUnit.Framework;

namespace HoneyGain.Orchestrator.Client.IntegrationTests.Service
{
    /// <summary>
    /// Exercises the orchestrator client against a scripted HTTP handler.
    /// </summary>
    [TestFixture]
    public sealed class OrchestratorClientIntegrationTests
    {
        private const string AccountEmail = "test@example.com";
        private const string AccountPassword = "dummy-password";
        private const string ApiKey = "dummy-api-key";
        private const string OrchestratorUrl = "https://example.com";

        private ScriptedHandler handler = null!;
        private HttpClient httpClient = null!;
        private OrchestratorClient client = null!;
        private OrchestratorSettings settings = null!;

        [SetUp]
        public void SetUp()
        {
            handler = new ScriptedHandler
            {
                Body = CreateSuccessfulResponse(AccountEmail, AccountPassword)
            };
            httpClient = new HttpClient(handler);
            client = new OrchestratorClient(httpClient);
            settings = new OrchestratorSettings
            {
                ApiKey = ApiKey,
                DeviceName = "honey-gain-box",
                Url = OrchestratorUrl
            };
        }

        [TearDown]
        public void TearDown() => httpClient.Dispose();

        [Test]
        public async Task GivenAValidAccount_WhenRequestingIt_ThenCredentialsAndRouteAreReturned()
        {
            AccountCredentials account = await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(account.EmailAddress, Is.EqualTo(AccountEmail));
                Assert.That(account.Password, Is.EqualTo(AccountPassword));
                Assert.That(handler.Request!.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(handler.Request.RequestUri!.PathAndQuery, Does.Contain("/Devices/honey-gain-box"));
                Assert.That(handler.Request.Headers.Authorization!.ToString(), Is.EqualTo("Bearer dummy-api-key"));
                Assert.That(handler.Request.Headers.GetValues("X-Client-ID").Single(), Is.EqualTo("HoneyGainOrchestratorClient"));
            });
        }

        [Test]
        public async Task GivenADeviceNameWithSpecialCharacters_WhenRequestingIt_ThenTheRouteIsEscaped()
        {
            settings.DeviceName = "my device/host";

            await client.GetAccountAsync(settings, CancellationToken.None);

            Assert.That(handler.Request!.RequestUri!.PathAndQuery, Does.Contain("/Devices/my%20device%2Fhost"));
        }

        [Test]
        public void GivenAnUnsuccessfulResponse_WhenRequestingIt_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.Body = "{ \"success\": false }";

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAMalformedResponse_WhenRequestingIt_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.Body = "{ not json";

            Assert.That(
                async () => await client.GetAccountAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenValidDeviceSettings_WhenRequestingThem_ThenSettingsAndRouteAreReturned()
        {
            handler.Body = CreateSuccessfulDeviceSettingsResponse();

            DeviceSettings deviceSettings = await client.GetDeviceSettingsAsync(settings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(deviceSettings.RetryIntervalMinutes, Is.EqualTo(15));
                Assert.That(deviceSettings.CollectingNetwork, Is.EqualTo(CollectingNetwork.Wifi));
                Assert.That(deviceSettings.BatteryLevelLimit, Is.EqualTo(80));
                Assert.That(deviceSettings.IsCollectingOnMobileDataWhileRoamingAllowed, Is.True);
                Assert.That(deviceSettings.WifiSsidBlacklist, Is.EqualTo(new[] { "blocked-ssid" }));
                Assert.That(handler.Request!.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(handler.Request.RequestUri!.PathAndQuery, Does.Contain("/Devices/honey-gain-box/settings"));
                Assert.That(handler.Request.Headers.Authorization!.ToString(), Is.EqualTo("Bearer dummy-api-key"));
                Assert.That(handler.Request.Headers.GetValues("X-Client-ID").Single(), Is.EqualTo("HoneyGainOrchestratorClient"));
            });
        }

        [Test]
        public async Task GivenAnUnknownCollectingNetwork_WhenRequestingDeviceSettings_ThenTheDefaultNetworkIsReturned()
        {
            handler.Body = CreateSuccessfulDeviceSettingsResponse("UnknownNetwork");

            DeviceSettings deviceSettings = await client.GetDeviceSettingsAsync(settings, CancellationToken.None);

            Assert.That(deviceSettings.CollectingNetwork, Is.EqualTo(DeviceSettings.DefaultCollectingNetwork));
        }

        [TestCase("UnknownNetwork", 15, 80)]
        public async Task GivenDeviceSettings_WhenRequestingThem_ThenTheNetworkIsParsedCaseInsensitively(
            string collectingNetwork,
            int retryIntervalMinutes,
            int batteryLevelLimit)
        {
            handler.Body = string.Concat(
                "{ \"success\": true, \"retryIntervalMinutes\": ", retryIntervalMinutes,
                ", \"collectingNetwork\": \"wifi\", \"batteryLevelLimit\": ", batteryLevelLimit,
                ", \"allowCollectingOnMobileDataWhileRoaming\": false, \"wifiSsidBlacklist\": [] }");

            DeviceSettings deviceSettings = await client.GetDeviceSettingsAsync(settings, CancellationToken.None);

            Assert.That(deviceSettings.CollectingNetwork, Is.EqualTo(CollectingNetwork.Wifi));
        }

        [Test]
        public void GivenAnUnsuccessfulDeviceSettingsResponse_WhenRequestingThem_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.Body = "{ \"success\": false }";

            Assert.That(
                async () => await client.GetDeviceSettingsAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAMalformedDeviceSettingsResponse_WhenRequestingThem_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.Body = "{ not json";

            Assert.That(
                async () => await client.GetDeviceSettingsAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenInvalidDeviceSettings_WhenRequestingThem_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.Body = CreateSuccessfulDeviceSettingsResponse(retryIntervalMinutes: 0);

            Assert.That(
                async () => await client.GetDeviceSettingsAsync(settings, CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public async Task GivenDeviceSettings_WhenAssigningThem_ThenRouteMethodAndBodyAreSent()
        {
            handler.Body = "{ \"success\": true }";

            DeviceSettingsRequest deviceSettings = new()
            {
                RetryIntervalMinutes = 25,
                CollectingNetwork = CollectingNetwork.MobileData,
                BatteryLevelLimit = 65,
                IsCollectingOnMobileDataWhileRoamingAllowed = true,
                WifiSsidBlacklist = ["blocked-ssid"]
            };

            await client.SetDeviceSettingsAsync(settings, deviceSettings, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(handler.Request!.Method, Is.EqualTo(HttpMethod.Put));
                Assert.That(handler.Request.RequestUri!.PathAndQuery, Does.Contain("/Devices/honey-gain-box/settings"));
                Assert.That(handler.Request.Headers.Authorization!.ToString(), Is.EqualTo("Bearer dummy-api-key"));
                Assert.That(handler.Request.Headers.GetValues("X-Client-ID").Single(), Is.EqualTo("HoneyGainOrchestratorClient"));
                Assert.That(handler.RequestBody, Does.Contain("\"retryIntervalMinutes\":25"));
                Assert.That(handler.RequestBody, Does.Contain("\"collectingNetwork\":\"MobileData\""));
                Assert.That(handler.RequestBody, Does.Contain("\"batteryLevelLimit\":65"));
                Assert.That(handler.RequestBody, Does.Contain("\"allowCollectingOnMobileDataWhileRoaming\":true"));
                Assert.That(handler.RequestBody, Does.Contain("\"wifiSsidBlacklist\":[\"blocked-ssid\"]"));
            });
        }

        [Test]
        public async Task GivenPartialDeviceSettings_WhenAssigningThem_ThenUnsetValuesAreSentAsNull()
        {
            handler.Body = "{ \"success\": true }";

            DeviceSettingsRequest deviceSettings = new()
            {
                BatteryLevelLimit = 65
            };

            await client.SetDeviceSettingsAsync(settings, deviceSettings, CancellationToken.None);

            Assert.That(handler.RequestBody, Does.Contain("\"retryIntervalMinutes\":null"));
            Assert.That(handler.RequestBody, Does.Contain("\"collectingNetwork\":null"));
            Assert.That(handler.RequestBody, Does.Contain("\"batteryLevelLimit\":65"));
            Assert.That(handler.RequestBody, Does.Contain("\"allowCollectingOnMobileDataWhileRoaming\":null"));
            Assert.That(handler.RequestBody, Does.Contain("\"wifiSsidBlacklist\":null"));
        }

        [Test]
        public void GivenAnUnsuccessfulAssignment_WhenAssigningDeviceSettings_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.StatusCode = HttpStatusCode.BadRequest;
            handler.Body = "{ \"success\": false }";

            Assert.That(
                async () => await client.SetDeviceSettingsAsync(
                    settings,
                    new DeviceSettingsRequest { BatteryLevelLimit = 65 },
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenAMalformedAssignmentResponse_WhenAssigningDeviceSettings_ThenAnInvalidOperationExceptionIsThrown()
        {
            handler.Body = "{ not json";

            Assert.That(
                async () => await client.SetDeviceSettingsAsync(
                    settings,
                    new DeviceSettingsRequest { BatteryLevelLimit = 65 },
                    CancellationToken.None),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void GivenInvalidDeviceSettings_WhenAssigningThem_ThenAnArgumentExceptionIsThrownBeforeAnyRequest()
        {
            Assert.That(
                async () => await client.SetDeviceSettingsAsync(
                    settings,
                    new DeviceSettingsRequest { RetryIntervalMinutes = 0 },
                    CancellationToken.None),
                Throws.ArgumentException);
            Assert.That(handler.Request, Is.Null);
        }

        private static string CreateSuccessfulDeviceSettingsResponse(
            string collectingNetwork = "Wifi",
            int retryIntervalMinutes = 15,
            int batteryLevelLimit = 80)
            => string.Concat(
                "{ \"success\": true, \"retryIntervalMinutes\": ", retryIntervalMinutes,
                ", \"collectingNetwork\": \"", collectingNetwork,
                "\", \"batteryLevelLimit\": ", batteryLevelLimit,
                ", \"allowCollectingOnMobileDataWhileRoaming\": true, \"wifiSsidBlacklist\": [\"blocked-ssid\"] }");

        private static string CreateSuccessfulResponse(string email, string password)
            => string.Concat(
                "{ \"success\": true, \"email\": \"", email,
                "\", \"password\": \"", password, "\" }");

        private sealed class ScriptedHandler : HttpMessageHandler
        {
            internal string Body { get; set; } = string.Empty;
            internal HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;
            internal string? RequestBody { get; private set; }
            internal HttpRequestMessage? Request { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                Request = request;
                RequestBody = request.Content is null
                    ? null
                    : await request.Content.ReadAsStringAsync(cancellationToken);

                return new HttpResponseMessage(StatusCode)
                {
                    Content = new StringContent(Body)
                };
            }
        }
    }
}
