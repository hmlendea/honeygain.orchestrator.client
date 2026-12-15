# Architecture

## Style

The library is a small port-and-adapter package: the consuming host supplies `HttpClient` and protected configuration, and the package supplies typed request, settings, persistence, and logging contracts.

## Components

| Component | Responsibility |
|-----------|----------------|
| `OrchestratorSettings` | Holds and validates the device name, HTTPS endpoint, and API key. |
| `IOrchestratorClient` / `OrchestratorClient` | Requests the device account and collecting settings over HTTPS and returns `AccountCredentials` or `DeviceSettings`. |
| `ISettingsStore` / `JsonSettingsStore` | Persists and reloads orchestrator settings in camelCase JSON. |
| `OrchestratorOperation` / `OrchestratorLogInfoKey` | Define structured logging operations and fields. |

## Request flow

1. The host builds `OrchestratorSettings` and validates it.
2. `OrchestratorClient` sends `GET /Devices/{deviceName}` through `NuciAPI.Client`.
3. The bearer API key and client identifier accompany the request.
4. A successful `GetAccountResponse` with an e-mail address and password becomes `AccountCredentials`. `GetDeviceSettingsAsync` sends `GET /Devices/{deviceName}/settings`; a successful `GetDeviceSettingsResponse` becomes `DeviceSettings`, with an unrecognised collecting network falling back to `Any`. `SetDeviceSettingsAsync` sends `PUT /Devices/{deviceName}/settings` with a `DeviceSettingsRequest`, where an unset value keeps the currently assigned value; a non-success response raises `InvalidOperationException`.
5. A non-success response, empty field, or malformed JSON raises `InvalidOperationException`.

## Construction

The client requires an `HttpClient`; an optional `NuciLog.Core` `ILogger` records the start and success of account and device-settings retrieval. The password is never logged.
