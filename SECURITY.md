# Security Policy

## 📑 Table of Contents

- [Supported Versions](#supported-versions)
- [Reporting a Vulnerability](#reporting-a-vulnerability)
- [Scope](#scope)
- [Disclosure Policy](#disclosure-policy)
- [Automated Security Scanning](#automated-security-scanning)
- [Safe Harbour](#safe-harbour)

## 🛡️ Supported Versions

| Version | Supported |
|---------|-----------|
| `master` | Yes |
| Published package versions | Security fixes are assessed according to severity and support capacity. |

## 🚨 Reporting a Vulnerability

Please do not report security vulnerabilities in public issues. Use the private GitHub security advisory process for this repository, or contact the maintainer through the repository's configured private reporting channel.

Include the affected version, a concise description, reproduction steps that do not expose credentials, and the impact. Never include API keys, passwords, or personal account data in a report.

## 📌 Scope

In scope:

- HTTPS endpoint validation and URI construction.
- Bearer-token handling and request metadata.
- JSON settings persistence and file replacement.
- Sensitive-data logging behaviour.
- Deserialisation and response validation.

Out of scope:

- Vulnerabilities in the consuming host, its secret store, or its `HttpClient` configuration.
- Vulnerabilities in the HoneyGain gatherers orchestrator service.
- Account credentials or data supplied in reports.

## 📢 Disclosure Policy

The maintainer acknowledges reports, validates them, coordinates a fix where appropriate, and publishes release information after a mitigation is available. Do not publicly disclose an issue before coordination.

## 🔍 Automated Security Scanning

`.github/workflows/security.yml` checks vulnerable NuGet packages and runs CodeQL analysis for C# on pushes, pull requests, and the weekly schedule.

## 🧾 Safe Harbour

Security research performed in good faith, without accessing or retaining data that does not belong to the researcher and without degrading service availability, is welcomed. Stop testing when a vulnerability is confirmed and report it privately.
