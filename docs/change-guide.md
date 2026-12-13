# Change guide

## Public contract

- `OrchestratorSettings` property names define the persisted JSON shape. Treat renames as breaking changes and migrate stored files.
- `IOrchestratorClient`, `ISettingsStore`, `AccountCredentials`, and the log-key types are public. Preserve their compatibility unless a breaking change is intentional.

## API changes

When the orchestrator request or response changes, update `GetAccountRequest`, `GetAccountResponse`, `OrchestratorClient`, the integration tests, and this documentation together.

## Tests

Add or update tests for every behaviour change. Run the full solution test command before opening a pull request.
