using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.Orchestrator.Client.Configuration;
using HoneyGain.Orchestrator.Client.Logging;

using NuciAPI.Client;
using NuciAPI.Responses;
using NuciLog.Core;

namespace HoneyGain.Orchestrator.Client.Service
{
    /// <summary>
    /// Retrieves accounts assigned to devices by the HoneyGain gatherers orchestrator.
    /// </summary>
    public sealed class OrchestratorClient : IOrchestratorClient
    {
        private const string ClientIdentifier = "HoneyGainOrchestratorClient";

        private readonly HttpClient httpClient;
        private readonly ILogger? logger;

        /// <summary>
        /// Initialises a new instance of the <see cref="OrchestratorClient"/> class.
        /// </summary>
        /// <param name="httpClient">The client that performs requests.</param>
        public OrchestratorClient(HttpClient httpClient)
            : this(httpClient, null) { }

        /// <summary>
        /// Initialises a new instance of the <see cref="OrchestratorClient"/> class.
        /// </summary>
        /// <param name="httpClient">The client that performs requests.</param>
        /// <param name="logger">The logger that records the account-retrieval steps.</param>
        public OrchestratorClient(HttpClient httpClient, ILogger? logger)
        {
            ArgumentNullException.ThrowIfNull(httpClient);

            this.httpClient = httpClient;
            this.logger = logger;
        }

        /// <inheritdoc/>
        public async Task<AccountCredentials> GetAccountAsync(
            OrchestratorSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);
            settings.Validate();
            cancellationToken.ThrowIfCancellationRequested();

            logger?.Info(
                OrchestratorOperation.AccountRetrieval,
                OperationStatus.Started,
                "Requesting a HoneyGain account from the orchestrator.",
                new LogInfo(OrchestratorLogInfoKey.DeviceName, settings.DeviceName));

            INuciApiClient apiClient = new NuciApiClient(settings.Url, httpClient);
            NuciApiResponse? response;

            try
            {
                response = await apiClient
                    .SendRequestAsync<GetAccountRequest, GetAccountResponse>(
                        HttpMethod.Get,
                        new GetAccountRequest { Name = settings.DeviceName },
                        new NuciApiRequestAuthorisationInfo
                        {
                            BearerToken = settings.ApiKey,
                            ClientId = ClientIdentifier
                        },
                        string.Concat("/Devices/", Uri.EscapeDataString(settings.DeviceName)))
                    .ConfigureAwait(false);
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException(
                    "The orchestrator did not return a valid HoneyGain account.",
                    exception);
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (response is not GetAccountResponse account ||
                !account.IsSuccessful ||
                string.IsNullOrWhiteSpace(account.Email) ||
                string.IsNullOrWhiteSpace(account.Password))
            {
                throw new InvalidOperationException("The orchestrator did not return a valid HoneyGain account.");
            }

            logger?.Info(
                OrchestratorOperation.AccountRetrieval,
                OperationStatus.Success,
                "Retrieved a HoneyGain account from the orchestrator.",
                new LogInfo(OrchestratorLogInfoKey.DeviceName, settings.DeviceName),
                new LogInfo(OrchestratorLogInfoKey.EmailAddress, account.Email));

            return new AccountCredentials(account.Email, account.Password);
        }
    }
}
