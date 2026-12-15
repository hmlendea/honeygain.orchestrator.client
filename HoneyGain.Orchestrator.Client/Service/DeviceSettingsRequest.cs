using System;
using System.Collections.Generic;

namespace HoneyGain.Orchestrator.Client.Service
{
    /// <summary>
    /// Contains the collecting settings to assign to a device, where an unset value keeps the
    /// value currently assigned by the orchestrator.
    /// </summary>
    public sealed class DeviceSettingsRequest
    {
        /// <summary>
        /// Gets or sets the interval, in minutes, between retries after a failed collection attempt,
        /// or <c>null</c> to keep the currently assigned interval.
        /// </summary>
        public int? RetryIntervalMinutes { get; set; }

        /// <summary>
        /// Gets or sets the network over which collecting is permitted,
        /// or <c>null</c> to keep the currently assigned network.
        /// </summary>
        public CollectingNetwork? CollectingNetwork { get; set; }

        /// <summary>
        /// Gets or sets the battery level at or above which collecting is permitted, as a percentage,
        /// or <c>null</c> to keep the currently assigned limit.
        /// </summary>
        public int? BatteryLevelLimit { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether collecting may use mobile data while roaming,
        /// or <c>null</c> to keep the currently assigned value.
        /// </summary>
        public bool? IsCollectingOnMobileDataWhileRoamingAllowed { get; set; }

        /// <summary>
        /// Gets or sets the exact Wi-Fi SSIDs over which collecting is not permitted,
        /// or <c>null</c> to keep the currently assigned blacklist.
        /// </summary>
        public IEnumerable<string>? WifiSsidBlacklist { get; set; }

        /// <summary>
        /// Validates the values that are set.
        /// </summary>
        public void Validate()
        {
            if (RetryIntervalMinutes is not null &&
                RetryIntervalMinutes <= 0)
            {
                throw new ArgumentException(
                    "The retry interval must be positive.",
                    nameof(RetryIntervalMinutes));
            }

            if (BatteryLevelLimit is not null &&
                BatteryLevelLimit < DeviceSettings.MinimumBatteryLevelLimit)
            {
                throw new ArgumentException(
                    $"The battery level limit must be at least {DeviceSettings.MinimumBatteryLevelLimit}.",
                    nameof(BatteryLevelLimit));
            }

            if (BatteryLevelLimit is not null &&
                BatteryLevelLimit > DeviceSettings.MaximumBatteryLevelLimit)
            {
                throw new ArgumentException(
                    $"The battery level limit must be at most {DeviceSettings.MaximumBatteryLevelLimit}.",
                    nameof(BatteryLevelLimit));
            }

            if (WifiSsidBlacklist is null)
            {
                return;
            }

            foreach (string wifiSsid in WifiSsidBlacklist)
            {
                if (string.IsNullOrWhiteSpace(wifiSsid))
                {
                    throw new ArgumentException(
                        "The Wi-Fi SSID blacklist must not contain blank entries.",
                        nameof(WifiSsidBlacklist));
                }
            }
        }
    }
}
