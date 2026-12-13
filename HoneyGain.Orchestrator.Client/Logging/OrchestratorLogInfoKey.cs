using NuciLog.Core;

namespace HoneyGain.Orchestrator.Client.Logging
{
    /// <summary>
    /// Defines the structured fields that the orchestrator client records.
    /// </summary>
    public sealed class OrchestratorLogInfoKey : LogInfoKey
    {
        /// <summary>
        /// Gets the key of the device name.
        /// </summary>
        public static OrchestratorLogInfoKey DeviceName => new(nameof(DeviceName));

        /// <summary>
        /// Gets the sensitive key of the retrieved account e-mail address.
        /// </summary>
        public static OrchestratorLogInfoKey EmailAddress => new(nameof(EmailAddress), true);

        private OrchestratorLogInfoKey(string name)
            : base(name) { }

        private OrchestratorLogInfoKey(string name, bool isSensitive)
            : base(name, isSensitive) { }
    }
}
