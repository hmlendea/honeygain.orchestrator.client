# Build and deployment

## Requirements

- .NET 10 SDK.

## Commands

```bash
dotnet restore HoneyGain.Orchestrator.Client.slnx
dotnet build HoneyGain.Orchestrator.Client.slnx -p:EnableSourceControlManagerQueries=false
dotnet test HoneyGain.Orchestrator.Client.slnx -p:EnableSourceControlManagerQueries=false
dotnet pack HoneyGain.Orchestrator.Client/HoneyGain.Orchestrator.Client.csproj -c Release -o ./nupkg
```

## Publication

- `.github/workflows/nuget-release.yml` publishes the package to NuGet.org when a release is published.
- `.github/workflows/github-release.yml` attaches the package and its SHA-256 checksum to the GitHub release.

## Consumers

The package targets `net10.0` and is consumed as a normal NuGet reference. No deployment step is required beyond package publication.
