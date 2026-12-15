using System;
using System.Collections.Generic;

namespace HoneyGain.Orchestrator.Client.Service.Mapping
{
    /// <summary>
    /// Converts device settings requests for assignment on the orchestrator.
    /// </summary>
    internal static class DeviceSettingsMappingExtensions
    {
        /// <summary>
        /// Converts the device settings request into the request sent to the orchestrator.
        /// </summary>
        /// <param name="request">The device settings request to convert.</param>
        /// <returns>The request sent to the orchestrator.</returns>
        internal static SetDeviceSettingsRequest ToWireRequest(this DeviceSettingsRequest request)
            => new()
            {
                RetryIntervalMinutes = request.RetryIntervalMinutes,
                CollectingNetwork = request.CollectingNetwork?.ToString(),
                BatteryLevelLimit = request.BatteryLevelLimit,
                AllowCollectingOnMobileDataWhileRoaming = request.IsCollectingOnMobileDataWhileRoamingAllowed,
                WifiSsidBlacklist = CopyWifiSsidBlacklist(request.WifiSsidBlacklist)
            };

        private static IList<string>? CopyWifiSsidBlacklist(IEnumerable<string>? wifiSsidBlacklist)
        {
            if (wifiSsidBlacklist is null)
            {
                return null;
            }

            List<string> ssids = [];

            foreach (string wifiSsid in wifiSsidBlacklist)
            {
                ssids.Add(wifiSsid);
            }

            return ssids;
        }
    }
}
