using NuciLog.Core;

namespace HoneyGain.Orchestrator.Client.Logging
{
    /// <summary>
    /// Defines orchestrator client operations.
    /// </summary>
    public sealed class OrchestratorOperation : Operation
    {
        /// <summary>
        /// Gets the operation of retrieving an account.
        /// </summary>
        public static OrchestratorOperation AccountRetrieval => new(nameof(AccountRetrieval));

        /// <summary>
        /// Gets the operation of retrieving the device settings.
        /// </summary>
        public static OrchestratorOperation DeviceSettingsRetrieval => new(nameof(DeviceSettingsRetrieval));

        /// <summary>
        /// Gets the operation of assigning the device settings.
        /// </summary>
        public static OrchestratorOperation DeviceSettingsAssignment => new(nameof(DeviceSettingsAssignment));

        private OrchestratorOperation(string name)
            : base(name) { }
    }
}
