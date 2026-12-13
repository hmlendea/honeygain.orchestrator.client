# Testing

## Layers

| Project | Scope |
|---------|-------|
| `HoneyGain.Orchestrator.Client.UnitTests` | Settings validation and small public behaviour. |
| `HoneyGain.Orchestrator.Client.IntegrationTests` | HTTP request shape, response handling, and JSON persistence. |
| `HoneyGain.Orchestrator.Client.ArchitectureTests` | Dependency boundaries and source conventions. |

## Command

```bash
dotnet test HoneyGain.Orchestrator.Client.slnx -p:EnableSourceControlManagerQueries=false
```

## Test data

Tests use reserved documentation values only: `test@example.com`, `example.com`, and dummy credentials. No real account or API key is required.
