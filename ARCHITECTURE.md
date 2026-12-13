# HoneyGain Orchestrator Client Architecture

This document describes the current architecture of the platform-independent HoneyGain orchestrator client library and its host boundary.

## 📑 Table of Contents

- [Purpose](#purpose)
- [System Context](#system-context)
- [Architectural Style](#architectural-style)
- [Runtime Process](#runtime-process)
- [Components](#components)
- [Data Architecture](#data-architecture)
- [Interfaces and Integrations](#interfaces-and-integrations)
- [Cross-Cutting Concerns](#cross-cutting-concerns)
  - [Security and Privacy](#security-and-privacy)
  - [Error Handling](#error-handling)
  - [Observability](#observability)
  - [Configuration](#configuration)
- [Dependency Direction and Rules](#dependency-direction-and-rules)
- [External Dependencies](#external-dependencies)
- [Deployment and Operations](#deployment-and-operations)
- [Compatibility Contracts](#compatibility-contracts)
- [Testing and Verification](#testing-and-verification)
- [Design Constraints](#design-constraints)
- [Extension Points](#extension-points)
- [Source Map](#source-map)
- [Related Documentation](#related-documentation)

## 🎯 Purpose

The library retrieves account credentials assigned to a device by the HoneyGain gatherers orchestrator and persists the settings required for that operation. This document records public boundaries and ownership for maintainers and consuming hosts.

## 🌐 System Context

The consuming host owns configuration and `HttpClient`. The library validates settings, sends one HTTPS request to the configured orchestrator, and returns credentials to the host. The orchestrator is an external trust boundary; the library does not host or persist the service-side account store.

```mermaid
flowchart LR
    Host[Consuming host] -->|settings, HttpClient| Library[HoneyGain Orchestrator Client]
    Library -->|GET /Devices/{name}, bearer key| Service[HoneyGain gatherers orchestrator]
    Service -->|account response| Library
    Library -->|AccountCredentials| Host
    Host -->|optional private directory| Store[(orchestrator-settings.json)]
```

The principal external boundaries are:
- **Consuming host:** Owns secrets, HTTP client lifetime, settings directory, and use of returned credentials.
- **Orchestrator service:** Authenticates the request and owns device-to-account assignment.

## 🏗️ Architectural Style

The library uses a small port-and-adapter design. Public interfaces define the client and settings-store seams; concrete adapters implement NuciAPI transport and JSON file persistence.

```mermaid
flowchart TB
    Host[Consuming host] --> Client[IOrchestratorClient]
    Client --> Adapter[OrchestratorClient]
    Adapter --> Nuci[NuciAPI.Client]
    Adapter --> Service[Orchestrator HTTPS endpoint]
    Host --> Store[ISettingsStore]
    Store --> Json[JsonSettingsStore]
```

The principal architecture boundaries are:
- **Configuration:** `OrchestratorSettings` validates the request contract.
- **Service:** `IOrchestratorClient` isolates account retrieval from the host.
- **Persistence:** `ISettingsStore` isolates settings storage from the host.
- **Logging:** Optional NuciLog primitives expose structured operation metadata.

## 🔄 Runtime Process

```mermaid
sequenceDiagram
    participant H as Host
    participant C as Client
    participant O as Orchestrator
    H->>C: GetAccountAsync(settings, token)
    C->>C: Validate settings
    C->>O: GET /Devices/{escaped name}
    O-->>C: Typed response
    C-->>H: AccountCredentials or exception
```

The principal runtime sequence is:
1. The host creates settings and an HTTP client.
2. `OrchestratorClient` validates settings and sends the typed request.
3. The client returns credentials or translates an invalid response to `InvalidOperationException`.

## 🧩 Components

| Component | Responsibility | Principal Dependencies | Lifetime or Ownership |
|-----------|----------------|------------------------|-----------------------|
| `OrchestratorSettings` | Holds and validates endpoint credentials. | .NET URI APIs | Host-owned |
| `OrchestratorClient` | Sends the account-assignment request. | `HttpClient`, `NuciAPI.Client` | Host-created |
| `JsonSettingsStore` | Reads and atomically writes settings JSON. | File system, `System.Text.Json` | Host-created |
| `AccountCredentials` | Carries returned account values. | None | Host-owned after return |

## 💾 Data Architecture

Settings are represented as camelCase JSON and are copied from defaults before persisted non-blank values are merged. Account credentials are returned in memory and are not persisted by this package.

```mermaid
flowchart LR
    Config[Host configuration] --> Settings[OrchestratorSettings]
    Settings --> Json[orchestrator-settings.json]
    Settings --> Request[Typed HTTP request]
    Response[Typed account response] --> Credentials[AccountCredentials]
```

| Data or Store | Owner | Representation and Storage | Lifecycle or Consistency |
|---------------|-------|----------------------------|--------------------------|
| `OrchestratorSettings` | Consuming host | In-memory object | Validated before request |
| Settings file | `JsonSettingsStore` | camelCase JSON in host directory | Atomically replaced on save |
| `AccountCredentials` | Consuming host | In-memory object | Returned per successful request |

## 🔌 Interfaces and Integrations

| Interface or Integration | Direction | Contract | Owner | Failure Semantics |
|--------------------------|-----------|----------|-------|-------------------|
| `IOrchestratorClient` | Outbound | `GetAccountAsync` | Library | Invalid response raises `InvalidOperationException`. |
| HoneyGain gatherers orchestrator | Outbound | HTTPS `GET /Devices/{name}` | External service | HTTP or response failure reaches the host as an exception. |
| `ISettingsStore` | Bidirectional | `Load` / `Save` | Host and library adapter | Read corruption falls back to defaults; write failures propagate. |

## 🔀 Key Processes

### Account retrieval

```mermaid
sequenceDiagram
    participant C as OrchestratorClient
    participant O as Orchestrator
    C->>C: Validate device, URL, and API key
    C->>O: Escaped device route with bearer authorisation
    O-->>C: Success response
    C->>C: Require non-blank e-mail and password
```

The client owns request construction and response validation. The host owns cancellation, retry policy, and credential use.

## 🧵 Cross-Cutting Concerns

### Security and Privacy

The URL must use HTTPS. The API key is supplied by the host and sent as a bearer token. The e-mail log field is sensitive, and the password is not logged. Hosts must protect configuration and returned credentials.

### Error Handling

Argument errors reject invalid local settings. Cancellation propagates. Malformed JSON and incomplete or unsuccessful responses become `InvalidOperationException`. The client does not retry; hosts choose an application-specific policy.

### Observability

When an `ILogger` is supplied, the client records account-retrieval start and success operations with structured device and sensitive e-mail fields. It does not expose a metrics or tracing backend.

### Configuration

| Configuration Area | Source | Responsibility | Supersede or Secret Policy |
|--------------------|--------|----------------|---------------------------|
| Endpoint and device | Host configuration or `JsonSettingsStore` | Selects the orchestrator route. | Host supplies values; URL must be HTTPS. |
| API key | Protected host configuration | Authorises the request. | Never commit or log the value. |

## 🧭 Dependency Direction and Rules

The production assembly depends on .NET, `NuciAPI.Client`, and `NuciLog.Core`. It does not depend on a host application, test project, or platform API.

```mermaid
flowchart LR
    Host[Consuming host] --> Package[HoneyGain.Orchestrator.Client]
    Package --> Api[NuciAPI.Client]
    Package --> Log[NuciLog.Core]
```

The principal dependency rules are:
- Hosts depend on the public package contracts.
- Production code must not depend on test projects or consuming applications.
- Settings persistence and HTTP transport remain replaceable through interfaces.

## 📦 External Dependencies

| Dependency | Responsibility | Integration Boundary | Architectural Consequence |
|------------|----------------|----------------------|---------------------------|
| `NuciAPI.Client` | Typed request/response transport. | `OrchestratorClient` | Couples request metadata to the NuciAPI contract. |
| `NuciLog.Core` | Operations, statuses, and sensitive log fields. | Optional logger parameter | Keeps logging structured without owning a sink. |

## 🚀 Deployment and Operations

The library is deployed as a NuGet dependency inside a consuming .NET 10 application. It has no process topology, listening port, service state, or independent scaling unit.

| Concern | Current Design | Architectural Consequence |
|---------|----------------|---------------------------|
| HTTP lifetime | Host supplies `HttpClient` | Host controls timeout and disposal. |
| Settings state | Host directory through `JsonSettingsStore` | Host controls permissions, backup, and deletion. |
| Release | NuGet and GitHub release workflows | Maintainers publish the package; consumers restore it. |

## 🛡️ Compatibility Contracts

| Contract | Owner | Invariant | Verification | Change Policy |
|----------|-------|-----------|--------------|---------------|
| Settings JSON | `JsonSettingsStore` | camelCase keys for `deviceName`, `url`, and `apiKey` | Integration tests | Rename only with migration. |
| Device route | `OrchestratorClient` | URI-escaped name in `GET /Devices/{name}` | Integration tests | Coordinate with service changes. |
| Public package API | Library | Public interfaces and credential property names remain stable | Build and architecture tests | Treat breaking changes as versioned changes. |

## ✅ Testing and Verification

The unit suite covers settings validation, the integration suite covers HTTP and JSON persistence, and architecture tests cover source and dependency conventions.

Execute the principal automated verification with:

```bash
dotnet test HoneyGain.Orchestrator.Client.slnx -p:EnableSourceControlManagerQueries=false
```

## ⚠️ Design Constraints

- **No host policy:** Retry, scheduling, and credential use remain outside the package.
- **External service contract:** Account retrieval depends on the orchestrator's typed response shape.
- **Secret ownership:** The host must protect API keys and returned passwords.
- **Target framework:** The package currently targets `net10.0`.

## 🔧 Extension Points

### HTTP transport

1. Construct the client with a host-configured `HttpClient`.
2. Configure timeout, handlers, and disposal in the consuming host.
3. Preserve HTTPS validation and cancellation propagation.

### Settings persistence

1. Implement `ISettingsStore` for another host storage mechanism.
2. Register or pass the implementation at the host composition boundary.
3. Preserve default fallback and non-blank merge semantics.

## 🗺️ Source Map

| Area | Path |
|------|------|
| Configuration | `HoneyGain.Orchestrator.Client/Configuration` |
| Logging | `HoneyGain.Orchestrator.Client/Logging` |
| Service | `HoneyGain.Orchestrator.Client/Service` |
| Unit tests | `HoneyGain.Orchestrator.Client.UnitTests` |
| Integration tests | `HoneyGain.Orchestrator.Client.IntegrationTests` |
| Architecture tests | `HoneyGain.Orchestrator.Client.ArchitectureTests` |

## 📚 Related Documentation

- [Configuration](docs/configuration.md) covers settings and JSON persistence.
- [Integrations](docs/integrations.md) covers the orchestrator HTTP contract.
- [Security](docs/security.md) covers secret and sensitive-data handling.
- [Testing](docs/testing.md) covers automated verification.
