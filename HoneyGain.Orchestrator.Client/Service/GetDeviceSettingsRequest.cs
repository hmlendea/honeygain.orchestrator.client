using System.Text.Json.Serialization;

using NuciAPI.Requests;

namespace HoneyGain.Orchestrator.Client.Service
{
    /// <summary>
    /// Requests the collecting settings assigned to a device.
    /// </summary>
    internal sealed class GetDeviceSettingsRequest : NuciApiRequest
    {
        /// <summary>
        /// Gets or sets the device name.
        /// </summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}
