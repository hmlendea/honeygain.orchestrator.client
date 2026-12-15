namespace HoneyGain.Orchestrator.Client.Service
{
    /// <summary>
    /// Identifies the network types over which collecting is permitted.
    /// </summary>
    public enum CollectingNetwork
    {
        /// <summary>
        /// Collecting is permitted over Wi-Fi only.
        /// </summary>
        Wifi,

        /// <summary>
        /// Collecting is permitted over mobile data only.
        /// </summary>
        MobileData,

        /// <summary>
        /// Collecting is permitted over both Wi-Fi and mobile data.
        /// </summary>
        Any
    }
}
