namespace HoneyGain.Orchestrator.Client.Configuration
{
    /// <summary>
    /// Persists orchestrator settings.
    /// </summary>
    public interface ISettingsStore
    {
        /// <summary>
        /// Gets the path of the persisted settings file.
        /// </summary>
        string FilePath { get; }

        /// <summary>
        /// Loads effective settings.
        /// </summary>
        OrchestratorSettings Load();

        /// <summary>
        /// Persists settings.
        /// </summary>
        /// <param name="settings">The settings to persist.</param>
        void Save(OrchestratorSettings settings);
    }
}
