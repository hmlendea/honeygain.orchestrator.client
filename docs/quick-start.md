# Quick start

## Install

```bash
dotnet add package HoneyGain.Orchestrator.Client
```

## Configure

Create `OrchestratorSettings` from protected host configuration. The URL must be absolute and use HTTPS; the device name and API key are required.

```csharp
OrchestratorSettings settings = new()
{
    ApiKey = apiKey,
    DeviceName = "honey-gain-box",
    Url = "https://orchestrator.example.com"
};
```

## Retrieve an account

Construct `OrchestratorClient` with the host's `HttpClient`, then call `GetAccountAsync` with a cancellation token. The returned `AccountCredentials` belong to the consuming host and must not be logged or persisted by default. Call `GetDeviceSettingsAsync` with the same settings and token to retrieve the device collecting settings as `DeviceSettings`. Call `SetDeviceSettingsAsync` with a `DeviceSettingsRequest` to assign collecting settings; values left unset keep the values currently assigned by the orchestrator.

## Persist settings

Use `JsonSettingsStore` with a private host directory when settings persistence is required. The store writes `orchestrator-settings.json` with camelCase property names and atomically replaces the previous file.
