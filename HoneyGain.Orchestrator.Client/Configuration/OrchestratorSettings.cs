using System;

namespace HoneyGain.Orchestrator.Client.Configuration
{
    /// <summary>
    /// Holds the endpoint and device credentials used to retrieve an account.
    /// </summary>
    public sealed class OrchestratorSettings
    {
        /// <summary>
        /// Gets the name of the configuration section that holds these settings.
        /// </summary>
        public static string SectionName => "orchestrator";

        /// <summary>
        /// Gets or sets the device name.
        /// </summary>
        public string DeviceName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the orchestrator URL.
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the API key used to retrieve the account.
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Validates the settings.
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(DeviceName))
            {
                throw new ArgumentException("The device name must be provided.", nameof(DeviceName));
            }

            if (string.IsNullOrWhiteSpace(Url))
            {
                throw new ArgumentException("The orchestrator URL must be provided.", nameof(Url));
            }

            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                throw new ArgumentException("The orchestrator API key must be provided.", nameof(ApiKey));
            }

            if (!Uri.TryCreate(Url, UriKind.Absolute, out Uri? uri))
            {
                throw new ArgumentException("The orchestrator URL must be absolute.", nameof(Url));
            }

            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("The orchestrator URL must use HTTPS.", nameof(Url));
            }
        }
    }
}
