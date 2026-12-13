using System.Threading;
using System.Threading.Tasks;

using HoneyGain.Orchestrator.Client.Configuration;

namespace HoneyGain.Orchestrator.Client.Service
{
    /// <summary>
    /// Retrieves account credentials assigned by the orchestrator.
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
    }
}
