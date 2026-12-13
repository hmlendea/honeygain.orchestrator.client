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

        private static string CreateSuccessfulResponse(string email, string password)
            => string.Concat(
                "{ \"success\": true, \"email\": \"", email,
                "\", \"password\": \"", password, "\" }");

        private sealed class ScriptedHandler : HttpMessageHandler
        {
            internal string Body { get; set; } = string.Empty;
            internal HttpRequestMessage? Request { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                Request = request;

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(Body)
                });
            }
        }
    }
}
