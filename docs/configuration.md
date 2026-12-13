# Configuration

## Settings

`OrchestratorSettings` holds three persisted values.

| Key | Type | Required | Rule |
|-----|------|----------|------|
| `deviceName` | string | Yes | Non-blank. |
| `url` | string | Yes | Absolute HTTPS URI. |
| `apiKey` | string | Yes | Non-blank bearer credential. |

## Persistence

`JsonSettingsStore` writes `orchestrator-settings.json` in a host-supplied directory. Reads are case-insensitive; writes use camelCase and are indented. Blank persisted values fall back to the supplied defaults, and malformed or unreadable files fall back entirely.

## Validation

`OrchestratorSettings.Validate` raises `ArgumentException` with the offending parameter name. Consuming hosts should validate before constructing or calling the client.
