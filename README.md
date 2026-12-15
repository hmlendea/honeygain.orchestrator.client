[![Donate](https://img.shields.io/badge/-%E2%99%A5%20Donate-%23ff69b4)](https://hmlendea.go.ro/funding)
[![Build Status](https://github.com/hmlendea/honeygain.orchestrator.client/actions/workflows/dotnet.yml/badge.svg)](https://github.com/hmlendea/honeygain.orchestrator.client/actions/workflows/dotnet.yml)
[![Security Scan](https://github.com/hmlendea/honeygain.orchestrator.client/actions/workflows/security.yml/badge.svg)](https://github.com/hmlendea/honeygain.orchestrator.client/actions/workflows/security.yml)
[![NuGet](https://img.shields.io/nuget/v/HoneyGain.Orchestrator.Client)](https://nuget.org/packages/HoneyGain.Orchestrator.Client)
[![License](https://img.shields.io/github/license/hmlendea/honeygain.orchestrator.client)](https://github.com/hmlendea/honeygain.orchestrator.client/blob/master/LICENSE)

# HoneyGain Orchestrator Client

HoneyGain Orchestrator Client is a .NET library for retrieving HoneyGain account credentials assigned to a device and persisting the client settings used for that request.

## 📑 Table of Contents

- [Capabilities](#capabilities)
- [Use Cases](#use-cases)
- [Usage](#usage)
- [Known Limitations](#known-limitations)
- [Installation](#installation)
  - [Package Manager Installation](#package-manager-installation)
- [Configuration](#configuration)
  - [Configuration Files](#configuration-files)
  - [Settings](#settings)
  - [Secret Management](#secret-management)
- [Compatibility](#compatibility)
- [Integrations](#integrations)
- [Privacy and Data](#privacy-and-data)
- [Development](#development)
  - [Requirements](#requirements)
  - [Setup](#setup)
  - [Build](#build)
  - [Test](#test)
  - [Static Analysis](#static-analysis)
  - [Dependencies](#dependencies)
- [GitHub Actions](#github-actions)
- [Project Structure](#project-structure)
  - [Projects and Packages](#projects-and-packages)
  - [Directories](#directories)
- [Architecture](#architecture)
- [Roadmap](#roadmap)
- [Documentation](#documentation)
- [API Reference](#api-reference)
- [Troubleshooting](#troubleshooting)
- [Contributing](#contributing)
- [Code of Conduct](#code-of-conduct)
- [Security](#security)
- [Support](#support)
- [Project Engagement](#project-engagement)
- [License](#license)

## ✨ Capabilities

- Validate HTTPS orchestrator settings and device credentials.
- Retrieve account credentials through the typed HoneyGain orchestrator API.
- Retrieve and assign the collecting settings of a device through the typed HoneyGain orchestrator API.
- Persist and reload settings through a camelCase JSON store with safe defaults.
- Expose reusable account, configuration, and logging contracts to consuming clients.

## 🎯 Use Cases

- **Client integration:** Add orchestrator account assignment to a HoneyGain client.
- **Configuration persistence:** Store endpoint, device, and API-key settings in a host-controlled directory.
- **Testing:** Use the public client interface and deterministic HTTP handlers in unit and integration tests.

## 🚀 Usage

```csharp
using HoneyGain.Orchestrator.Client.Configuration;
using HoneyGain.Orchestrator.Client.Service;

OrchestratorSettings settings = new()
{
    ApiKey = apiKeyFromProtectedConfiguration,
    DeviceName = "honey-gain-box",
    Url = "https://orchestrator.example.com"
};

IOrchestratorClient client = new OrchestratorClient(httpClient);
AccountCredentials account = await client.GetAccountAsync(settings, cancellationToken);
```

## ⚠️ Known Limitations

- The package does not create or own the consuming application's `HttpClient`.
- The API key and returned account password must be supplied and protected by the consuming host.
- The package does not expose a server, account store, or client-specific retry policy.

## 📦 Installation

[![Obtain it from NuGet](https://raw.githubusercontent.com/hmlendea/readme-assets/master/badges/stores/nuget.png)](https://nuget.org/packages/HoneyGain.Orchestrator.Client)

### Package Manager Installation

```bash
dotnet add package HoneyGain.Orchestrator.Client
```

Or, via the `Package Manager Console`:
```powershell
Install-Package HoneyGain.Orchestrator.Client
```

## ⚙️ Configuration

The host supplies `OrchestratorSettings` and may persist them through `JsonSettingsStore`.

### Configuration Files

| File | Scope | Purpose |
|------|-------|---------|
| `orchestrator-settings.json` | Consuming host | Persists the device name, HTTPS endpoint, and API key in the host-controlled directory. |

### Settings

The subsequent settings are recognised:
| Section | Key | Type | Default | Required | Description |
|---------|-----|------|---------|----------|-------------|
| Orchestrator | `deviceName` | string | empty | Yes | Device name sent to the orchestrator. |
| Orchestrator | `url` | string | empty | Yes | HTTPS orchestrator base URL. |
| Orchestrator | `apiKey` | string | empty | Yes | Bearer credential for account retrieval. |

### Secret Management

Read `apiKey` from protected host configuration or a secret store. Never commit it or write returned account passwords to logs.

## 🧩 Compatibility

| Component | Supported Versions | Notes |
|-----------|--------------------|-------|
| .NET | 10.0 | The library and test projects target `net10.0`. |
| HoneyGain gatherers orchestrator | Current `Devices/{name}` contract | Requests use the typed NuciAPI client and HTTPS. |

## 🔌 Integrations

| Integration | Compatibility | Purpose | Required |
|-------------|---------------|---------|----------|
| HoneyGain gatherers orchestrator | HTTPS `GET /Devices/{name}` | Assigns account credentials to a device. | Yes |
| NuciAPI.Client | 1.2.4 | Serialises requests and validates responses. | Yes |
| NuciLog.Core | 3.1.2 | Supplies optional structured logging primitives. | Yes |

## 🛡️ Privacy and Data

HoneyGain Orchestrator Client transmits the configured device name and API key to the configured orchestrator and returns the assigned account credentials to the consuming host.

For the detailed description of how the application handles privacy and personal data, see the [Privacy Statement](./PRIVACY.md).

| Data | Purpose | Storage | Retention | Optional |
|------|---------|---------|-----------|----------|
| Device name | Identify the orchestrator assignment | Host request and orchestrator service | Host- and service-controlled | No |
| API key | Authorise the account request | Host-protected configuration and request header | Host-controlled | No |
| Account credentials | Start the consuming HoneyGain workload | Host memory and consuming process | Host-controlled | No |

## 🛠️ Development

### Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Setup

```bash
git clone https://github.com/hmlendea/honeygain.orchestrator.client.git
cd honeygain.orchestrator.client
dotnet restore HoneyGain.Orchestrator.Client.slnx
```

### Build

```bash
dotnet build HoneyGain.Orchestrator.Client.slnx -p:EnableSourceControlManagerQueries=false
```

### Test

```bash
dotnet test HoneyGain.Orchestrator.Client.slnx -p:EnableSourceControlManagerQueries=false
```

### Static Analysis

```bash
dotnet list HoneyGain.Orchestrator.Client.slnx package --vulnerable --include-transitive
```

### Dependencies

| Package | Version | Scope | Purpose |
|---------|---------|-------|---------|
| `NuciAPI.Client` | 1.2.4 | Runtime | Typed orchestrator API requests. |
| `NuciLog.Core` | 3.1.2 | Runtime | Optional structured logging primitives. |
| `Microsoft.CodeAnalysis.CSharp` | 5.12.0 | Development | Source and semantic convention analysis. |
| `Moq` | 4.21.0 | Development | Unit-test doubles. |
| `NUnit` | 5.0.0 | Development | Test framework. |
| `TngTech.ArchUnitNET.NUnit` | 0.13.5 | Development | Architecture rules. |

## ⚙️ GitHub Actions

| Workflow | Purpose | What it does |
|----------|---------|--------------|
| [.NET](https://github.com/hmlendea/honeygain.orchestrator.client/blob/master/.github/workflows/dotnet.yml) | Build and test | Restores, builds, and tests the solution on pushes and pull requests to `master`. |
| [Security](https://github.com/hmlendea/honeygain.orchestrator.client/blob/master/.github/workflows/security.yml) | Security analysis | Checks vulnerable packages and runs CodeQL analysis. |
| [GitHub Release](https://github.com/hmlendea/honeygain.orchestrator.client/blob/master/.github/workflows/github-release.yml) | GitHub package release | Packs the library and uploads the NuGet package to a published GitHub release. |
| [NuGet.org Release](https://github.com/hmlendea/honeygain.orchestrator.client/blob/master/.github/workflows/nuget-release.yml) | NuGet package publication | Packs the library and publishes it to NuGet.org through trusted publishing. |

## 🗂️ Project Structure

The solution contains the library and separate unit, integration, and architecture-test projects.

### Projects and Packages

| Project | Type | Purpose |
|---------|------|---------|
| `HoneyGain.Orchestrator.Client` | .NET library | Orchestrator settings, account retrieval, persistence, and logging contracts. |
| `HoneyGain.Orchestrator.Client.UnitTests` | NUnit test project | Unit tests for settings and public client behaviour. |
| `HoneyGain.Orchestrator.Client.IntegrationTests` | NUnit test project | HTTP and JSON persistence integration tests. |
| `HoneyGain.Orchestrator.Client.ArchitectureTests` | NUnit test project | Dependency and source-convention tests. |

### Directories

| Directory | Purpose |
|-----------|---------|
| `HoneyGain.Orchestrator.Client/Configuration` | Settings models and JSON persistence. |
| `HoneyGain.Orchestrator.Client/Logging` | Structured operation and log-key definitions. |
| `HoneyGain.Orchestrator.Client/Service` | Orchestrator request, response, and client contracts. |
| `docs/` | Architecture, configuration, security, and maintenance documentation. |

## 🏗️ Architecture

HoneyGain Orchestrator Client is a platform-independent client library with configuration, persistence, HTTP, and optional logging boundaries.

See the [Architecture Documentation](./ARCHITECTURE.md) for the system context, principal components, runtime processes, ownership boundaries, dependencies, constraints, and extension points.

## 🗺️ Roadmap

See [ROADMAP.md](./ROADMAP.md) for planned work and forthcoming changes.

## 📚 Documentation

The repository contains detailed documentation for contributors and consuming hosts.

| Resource | Description |
|----------|-------------|
| [Quick start](./docs/quick-start.md) | Build, test, and package orientation. |
| [Configuration](./docs/configuration.md) | Settings, defaults, and persistence. |
| [Architecture](./docs/architecture.md) | Client boundaries and request flow. |
| [Troubleshooting](./docs/troubleshooting.md) | Common development and integration symptoms. |

## 🌐 API Reference

See the [API reference](./docs/api-reference/INDEX.md) for public configuration, logging, and service contracts.

## 🩺 Troubleshooting

See [Troubleshooting Guide](./docs/troubleshooting.md) for diagnostic procedures and resolutions to recurring problems.

## 🤝 Contributing

You are welcome to submit any suggestion, feedback, or modification to this project.

When doing so, please:
- Maintain cross-platform compatibility
- Preserve the existing public contract unless a breaking change is intentional
- Submit focused pull requests that conform to the existing code style
- Maintain your branch synchronised with `master`
- Revise the documentation when functionality changes
- Properly test all modifications, including edge cases and error conditions
- Include tests for additional or modified functionality
- Raise a new [issue](https://github.com/hmlendea/honeygain.orchestrator.client/issues) for problems or suggestions

See the [Contributing Guidelines](./CONTRIBUTING.md) for details on how to report issues, suggest enhancements, and submit changes.

## 📜 Code of Conduct

See the [Code of Conduct](./CODE_OF_CONDUCT.md) for the standards of conduct expected in all project spaces.

## 🔒 Security

HoneyGain Orchestrator Client receives security reports through the coordinated disclosure process described in the repository policy.

For information on reporting security vulnerabilities, see the [Security Policy](./SECURITY.md).

## 💬 Support

For support, please [open an issue](https://github.com/hmlendea/honeygain.orchestrator.client/issues).

## 💝 Project Engagement

Discovered a problem with HoneyGain Orchestrator Client or have a suggestion for it? [Open an issue](https://github.com/hmlendea/honeygain.orchestrator.client/issues)!

If you find this project useful, consider [funding it](https://hmlendea.go.ro/funding) or starring ⭐️ it on GitHub!

[![Donate](https://raw.githubusercontent.com/hmlendea/readme-assets/master/donate_generic.png)](https://hmlendea.go.ro/funding)

## 📄 License

This project is being distributed under the `GNU General Public License v3.0` or later.
See [LICENSE](./LICENSE) for additional information.
