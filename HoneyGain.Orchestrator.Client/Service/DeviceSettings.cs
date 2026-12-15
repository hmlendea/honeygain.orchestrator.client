using System;
using System.Collections.Generic;

namespace HoneyGain.Orchestrator.Client.Service
{
    /// <summary>
    /// Contains the collecting settings assigned to a device by the orchestrator.
    /// </summary>
    public sealed class DeviceSettings
    {
        /// <summary>
        /// Gets the default interval, in minutes, between retries after a failed collection attempt.
        /// </summary>
        public static int DefaultRetryIntervalMinutes => 10;

        /// <summary>
        /// Gets the default network over which collecting is permitted.
        /// </summary>
        public static CollectingNetwork DefaultCollectingNetwork => CollectingNetwork.Any;

        /// <summary>
        /// Gets the default battery level at or above which collecting is permitted, as a percentage.
        /// </summary>
        public static int DefaultBatteryLevelLimit => 50;

        /// <summary>
        /// Gets the default value indicating whether collecting may use mobile data while roaming.
        /// </summary>
        public static bool IsCollectingOnMobileDataWhileRoamingAllowedByDefault => false;

        /// <summary>
        /// Gets the lowest accepted battery level limit, as a percentage.
        /// </summary>
        public static int MinimumBatteryLevelLimit => 1;

        /// <summary>
        /// Gets the highest accepted battery level limit, as a percentage.
        /// </summary>
        public static int MaximumBatteryLevelLimit => 100;

        /// <summary>
        /// Gets or sets the interval, in minutes, between retries after a failed collection attempt.
        /// </summary>
        public int RetryIntervalMinutes { get; set; } = DefaultRetryIntervalMinutes;

        /// <summary>
        /// Gets or sets the network over which collecting is permitted.
        /// </summary>
        public CollectingNetwork CollectingNetwork { get; set; } = DefaultCollectingNetwork;

        /// <summary>
        /// Gets or sets the battery level at or above which collecting is permitted, as a percentage.
        /// </summary>
        public int BatteryLevelLimit { get; set; } = DefaultBatteryLevelLimit;

        /// <summary>
        /// Gets or sets a value indicating whether collecting may use mobile data while roaming.
        /// </summary>
        public bool IsCollectingOnMobileDataWhileRoamingAllowed { get; set; } =
            IsCollectingOnMobileDataWhileRoamingAllowedByDefault;

        /// <summary>
        /// Gets or sets the exact Wi-Fi SSIDs over which collecting is not permitted.
        /// </summary>
        public IEnumerable<string> WifiSsidBlacklist { get; set; } = [];

        /// <summary>
        /// Validates the settings.
        /// </summary>
        public void Validate()
        {
            if (RetryIntervalMinutes <= 0)
            {
                throw new ArgumentException(
                    "The retry interval must be positive.",
                    nameof(RetryIntervalMinutes));
            }

            if (BatteryLevelLimit < MinimumBatteryLevelLimit ||
                BatteryLevelLimit > MaximumBatteryLevelLimit)
            {
                throw new ArgumentException(
                    $"The battery level limit must be between {MinimumBatteryLevelLimit} and {MaximumBatteryLevelLimit}.",
                    nameof(BatteryLevelLimit));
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
