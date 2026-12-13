using System;
using System.IO;
using System.Text.Json;

namespace HoneyGain.Orchestrator.Client.Configuration
{
    /// <summary>
    /// Persists orchestrator settings in a camelCase JSON file.
    /// </summary>
    public sealed class JsonSettingsStore : ISettingsStore
    {
        private const string FileName = "orchestrator-settings.json";

        private static readonly JsonSerializerOptions readOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private static readonly JsonSerializerOptions writeOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly string directory;
        private readonly OrchestratorSettings defaults;

        /// <summary>
        /// Gets the path of the persisted settings file.
        /// </summary>
        public string FilePath => Path.Combine(directory, FileName);

        /// <summary>
        /// Initialises a new instance of the <see cref="JsonSettingsStore"/> class.
        /// </summary>
        /// <param name="directory">The directory that stores the settings file.</param>
        /// <param name="defaults">The settings used for missing values.</param>
        public JsonSettingsStore(string directory, OrchestratorSettings defaults)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(directory);
            ArgumentNullException.ThrowIfNull(defaults);

            this.directory = directory;
            this.defaults = defaults;
        }

        /// <inheritdoc/>
        public OrchestratorSettings Load()
        {
            OrchestratorSettings settings = new()
            {
                ApiKey = defaults.ApiKey,
                DeviceName = defaults.DeviceName,
                Url = defaults.Url
            };
            OrchestratorSettings? persisted = TryRead();

            if (persisted is not null)
            {
                if (!string.IsNullOrWhiteSpace(persisted.ApiKey))
                {
                    settings.ApiKey = persisted.ApiKey;
                }

                if (!string.IsNullOrWhiteSpace(persisted.DeviceName))
                {
                    settings.DeviceName = persisted.DeviceName;
                }

                if (!string.IsNullOrWhiteSpace(persisted.Url))
                {
                    settings.Url = persisted.Url;
                }
            }

            return settings;
        }

        /// <inheritdoc/>
        public void Save(OrchestratorSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            Directory.CreateDirectory(directory);

            string temporaryPath = string.Concat(FilePath, ".tmp");
            string json = JsonSerializer.Serialize(settings, writeOptions);

            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, FilePath, true);
        }

        private OrchestratorSettings? TryRead()
        {
            if (!File.Exists(FilePath))
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(FilePath);

                if (string.IsNullOrWhiteSpace(json))
                {
                    return null;
                }

                return JsonSerializer.Deserialize<OrchestratorSettings>(json, readOptions);
            }
            catch (JsonException)
            {
                return null;
            }
            catch (IOException)
            {
                return null;
            }
        }
    }
}
