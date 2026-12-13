# HoneyGain Orchestrator Client Roadmap

This roadmap covers planned evolution of the shared orchestrator client. Priorities are indicative rather than committed.

## 📑 Table of Contents

- [Current Focus](#current-focus)
- [Planned Labour](#planned-labour)
- [Objectives](#objectives)
- [Dependencies and Risks](#dependencies-and-risks)
- [Out of Scope](#out-of-scope)
- [Contribution](#contribution)
- [Support](#support)

## 🎯 Current Focus

- Stabilise the public settings, persistence, and account-retrieval contracts.
- Publish the first package release and migrate consuming HoneyGain clients.

## 🗺️ Planned Labour

### Near-Term Horizon

- Add broader response-contract coverage.
- Document supported orchestrator API versions.

### Mid-Term Horizon

- Add dependency-injection registration helpers if multiple consumers require them.

### No Fixed Horizon

- Add optional resilience policies without forcing a host-specific scheduler.

## 🧱 Objectives

- Keep the package platform-independent.
- Keep credentials out of logs and source control.
- Preserve stable JSON and HTTP contracts.

## ⚠️ Dependencies and Risks

- The package depends on the orchestrator response contract and `NuciAPI.Client`.
- API-key protection remains the consuming host's responsibility.

## 🚫 Out of Scope

- Hosting the orchestrator service.
- Scheduling application-specific retries.
- Storing HoneyGain accounts or credentials remotely.

## 🤝 Contribution

See [CONTRIBUTING.md](./CONTRIBUTING.md).

## 💬 Support

Use the repository issue tracker for support and proposals.
