using System.Collections.Generic;
using System.Text.Json.Serialization;

using NuciAPI.Requests;

namespace HoneyGain.Orchestrator.Client.Service
{
    /// <summary>
    /// Requests the collecting settings to assign to a device, where a <c>null</c> value keeps the
    /// value currently assigned by the orchestrator.
    /// </summary>
    internal sealed class SetDeviceSettingsRequest : NuciApiRequest
    {
        /// <summary>
        /// Gets or sets the interval, in minutes, between retries after a failed collection attempt.
        /// </summary>
        [JsonPropertyName("retryIntervalMinutes")]
        public int? RetryIntervalMinutes { get; set; }

        /// <summary>
        /// Gets or sets the network over which collecting is permitted.
        /// </summary>
        [JsonPropertyName("collectingNetwork")]
        public string? CollectingNetwork { get; set; }

        /// <summary>
        /// Gets or sets the battery level at or above which collecting is permitted, as a percentage.
        /// </summary>
        [JsonPropertyName("batteryLevelLimit")]
        public int? BatteryLevelLimit { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether collecting may use mobile data while roaming.
        /// </summary>
        [JsonPropertyName("allowCollectingOnMobileDataWhileRoaming")]
        public bool? AllowCollectingOnMobileDataWhileRoaming { get; set; }

        /// <summary>
        /// Gets or sets the exact Wi-Fi SSIDs over which collecting is not permitted.
        /// </summary>
        [JsonPropertyName("wifiSsidBlacklist")]
        public IEnumerable<string>? WifiSsidBlacklist { get; set; }
    }
}
