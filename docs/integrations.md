# Integrations

## HoneyGain gatherers orchestrator

| Aspect | Value |
|--------|-------|
| Route | `GET /Devices/{deviceName}` |
| Transport | HTTPS |
| Authorisation | Bearer API key plus `X-Client-ID: HoneyGainOrchestratorClient` |
| Success body | NuciAPI success response with `email` and `password`. |

The device name is URI-escaped before it is placed in the route. Requests and responses are serialised by `NuciAPI.Client`.
