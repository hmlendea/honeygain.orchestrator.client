# Repository overview

## Purpose

Provide one reusable, host-independent client for the HoneyGain gatherers orchestrator.

## Entry points

- `HoneyGain.Orchestrator.Client/Service/OrchestratorClient.cs` performs the account request.
- `HoneyGain.Orchestrator.Client/Configuration/OrchestratorSettings.cs` defines and validates the request settings.
- `HoneyGain.Orchestrator.Client/Configuration/JsonSettingsStore.cs` persists and reloads settings.

## Projects

- `HoneyGain.Orchestrator.Client` is the published library.
- `HoneyGain.Orchestrator.Client.UnitTests` verifies settings and small public behaviour.
- `HoneyGain.Orchestrator.Client.IntegrationTests` verifies HTTP and JSON persistence against real infrastructure doubles.
- `HoneyGain.Orchestrator.Client.ArchitectureTests` enforces dependency and source conventions.

## Scope boundary

The package does not create an HTTP client, store accounts remotely, schedule retries, or host a server. Consuming applications own those concerns.
