using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using HoneyGain.Orchestrator.Client.Configuration;
using HoneyGain.Orchestrator.Client.Logging;
using HoneyGain.Orchestrator.Client.Service.Mapping;

using NuciAPI.Client;
using NuciAPI.Requests;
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
        private const string DeviceRoutePrefix = "/Devices/";
        private const string InvalidAccountMessage = "The orchestrator did not return a valid HoneyGain account.";
        private const string InvalidCollectingSettingsMessage = "The orchestrator did not return valid collecting settings.";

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
                        string.Concat(DeviceRoutePrefix, Uri.EscapeDataString(settings.DeviceName)))
                    .ConfigureAwait(false);
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException(
                    InvalidAccountMessage,
                    exception);
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (response is not GetAccountResponse account)
            {
                throw new InvalidOperationException(InvalidAccountMessage);
            }

            if (!account.IsSuccessful ||
                string.IsNullOrWhiteSpace(account.Email) ||
                string.IsNullOrWhiteSpace(account.Password))
            {
                throw new InvalidOperationException(InvalidAccountMessage);
            }

            logger?.Info(
                OrchestratorOperation.AccountRetrieval,
                OperationStatus.Success,
                "Retrieved a HoneyGain account from the orchestrator.",
                new LogInfo(OrchestratorLogInfoKey.DeviceName, settings.DeviceName),
                new LogInfo(OrchestratorLogInfoKey.EmailAddress, account.Email));

            return new AccountCredentials(account.Email, account.Password);
        }

        /// <inheritdoc/>
        public async Task<DeviceSettings> GetDeviceSettingsAsync(
            OrchestratorSettings settings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);
            settings.Validate();
            cancellationToken.ThrowIfCancellationRequested();

            logger?.Info(
                OrchestratorOperation.DeviceSettingsRetrieval,
                OperationStatus.Started,
                "Requesting the collecting settings from the orchestrator.",
                new LogInfo(OrchestratorLogInfoKey.DeviceName, settings.DeviceName));

            GetDeviceSettingsResponse? response = await SendRequestAsync<GetDeviceSettingsRequest, GetDeviceSettingsResponse>(
                settings,
                HttpMethod.Get,
                string.Concat(DeviceRoutePrefix, Uri.EscapeDataString(settings.DeviceName), "/settings"),
                new GetDeviceSettingsRequest { Name = settings.DeviceName },
                InvalidCollectingSettingsMessage,
                cancellationToken)
                .ConfigureAwait(false);

            if (response is null ||
                !response.IsSuccessful)
            {
                throw new InvalidOperationException(InvalidCollectingSettingsMessage);
            }

            DeviceSettings deviceSettings = new()
            {
                RetryIntervalMinutes = response.RetryIntervalMinutes,
                CollectingNetwork = ParseCollectingNetwork(response.CollectingNetwork),
                BatteryLevelLimit = response.BatteryLevelLimit,
                IsCollectingOnMobileDataWhileRoamingAllowed = response.IsCollectingOnMobileDataWhileRoamingAllowed,
                WifiSsidBlacklist = response.WifiSsidBlacklist
            };

            try
            {
                deviceSettings.Validate();
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException(
                    InvalidCollectingSettingsMessage,
                    exception);
            }

            logger?.Info(
                OrchestratorOperation.DeviceSettingsRetrieval,
                OperationStatus.Success,
                "Retrieved the collecting settings from the orchestrator.",
                new LogInfo(OrchestratorLogInfoKey.DeviceName, settings.DeviceName));

            return deviceSettings;
        }

        /// <inheritdoc/>
        public async Task SetDeviceSettingsAsync(
            OrchestratorSettings settings,
            DeviceSettingsRequest deviceSettings,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(deviceSettings);
            settings.Validate();
            deviceSettings.Validate();
            cancellationToken.ThrowIfCancellationRequested();

            logger?.Info(
                OrchestratorOperation.DeviceSettingsAssignment,
                OperationStatus.Started,
                "Assigning the collecting settings on the orchestrator.",
                new LogInfo(OrchestratorLogInfoKey.DeviceName, settings.DeviceName));

            SetDeviceSettingsResponse? response = await SendRequestAsync<SetDeviceSettingsRequest, SetDeviceSettingsResponse>(
                settings,
                HttpMethod.Put,
                string.Concat(DeviceRoutePrefix, Uri.EscapeDataString(settings.DeviceName), "/settings"),
                deviceSettings.ToWireRequest(),
                "The orchestrator did not assign the collecting settings.",
                cancellationToken)
                .ConfigureAwait(false);

            if (response is null ||
                !response.IsSuccessful)
            {
                throw new InvalidOperationException("The orchestrator did not assign the collecting settings.");
            }

            logger?.Info(
                OrchestratorOperation.DeviceSettingsAssignment,
                OperationStatus.Success,
                "Assigned the collecting settings on the orchestrator.",
                new LogInfo(OrchestratorLogInfoKey.DeviceName, settings.DeviceName));
        }

        private async Task<TResponse?> SendRequestAsync<TRequest, TResponse>(
            OrchestratorSettings settings,
            HttpMethod method,
            string route,
            TRequest request,
            string invalidResponseMessage,
            CancellationToken cancellationToken)
            where TRequest : NuciApiRequest
            where TResponse : NuciApiResponse
        {
            INuciApiClient apiClient = new NuciApiClient(settings.Url, httpClient);

            try
            {
                NuciApiResponse? response = await apiClient
                    .SendRequestAsync<TRequest, TResponse>(
                        method,
                        request,
                        new NuciApiRequestAuthorisationInfo
                        {
                            BearerToken = settings.ApiKey,
                            ClientId = ClientIdentifier
                        },
                        route)
                    .ConfigureAwait(false);

                cancellationToken.ThrowIfCancellationRequested();

                return response as TResponse;
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException(invalidResponseMessage, exception);
            }
        }

        private static CollectingNetwork ParseCollectingNetwork(string value)
        {
            if (Enum.TryParse(value, true, out CollectingNetwork network) &&
                Enum.IsDefined(network))
            {
                return network;
            }

            return DeviceSettings.DefaultCollectingNetwork;
        }
    }
}
