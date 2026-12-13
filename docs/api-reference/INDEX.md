# API reference

## Configuration

- `OrchestratorSettings`: `SectionName`, `DeviceName`, `Url`, `ApiKey`, `Validate`.
- `ISettingsStore`: `FilePath`, `Load`, `Save`.
- `JsonSettingsStore`: constructor `(string directory, OrchestratorSettings defaults)`.

## Service

- `IOrchestratorClient`: `GetAccountAsync(OrchestratorSettings, CancellationToken)`.
- `OrchestratorClient`: constructors `(HttpClient)` and `(HttpClient, ILogger?)`.
- `AccountCredentials`: `EmailAddress`, `Password`.

## Logging

- `OrchestratorOperation.AccountRetrieval`.
- `OrchestratorLogInfoKey.DeviceName`, `OrchestratorLogInfoKey.EmailAddress`.
