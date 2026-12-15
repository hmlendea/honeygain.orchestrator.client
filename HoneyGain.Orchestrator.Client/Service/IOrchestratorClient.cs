using System.Threading;
using System.Threading.Tasks;

using HoneyGain.Orchestrator.Client.Configuration;

namespace HoneyGain.Orchestrator.Client.Service
{
    /// <summary>
    /// Retrieves account credentials and collecting settings assigned by the orchestrator.
    /// </summary>
    public interface IOrchestratorClient
    {
        /// <summary>
        /// Retrieves the account assigned to the configured device.
        /// </summary>
        /// <param name="settings">The endpoint and device settings.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The retrieved account credentials.</returns>
        Task<AccountCredentials> GetAccountAsync(
            OrchestratorSettings settings,
            CancellationToken cancellationToken);

        /// <summary>
        /// Retrieves the collecting settings assigned to the configured device.
        /// </summary>
        /// <param name="settings">The endpoint and device settings.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The retrieved device settings.</returns>
        Task<DeviceSettings> GetDeviceSettingsAsync(
            OrchestratorSettings settings,
            CancellationToken cancellationToken);

        /// <summary>
        /// Assigns the collecting settings to the configured device, keeping every value that is
        /// not set in <paramref name="deviceSettings"/>.
        /// </summary>
        /// <param name="settings">The endpoint and device settings.</param>
        /// <param name="deviceSettings">The collecting settings to assign.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The task that performs the assignment.</returns>
        Task SetDeviceSettingsAsync(
            OrchestratorSettings settings,
            DeviceSettingsRequest deviceSettings,
            CancellationToken cancellationToken);
    }
}
