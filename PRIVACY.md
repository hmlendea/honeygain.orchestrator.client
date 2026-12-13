# Privacy and Personal Data

## 📑 Table of Contents

- [What This Document Covers](#what-this-document-covers)
- [Self-Hosted Deployments](#self-hosted-deployments)
- [Data We Handle](#data-we-handle)
- [Processing and Use](#processing-and-use)
- [Storage, Retention, and Deletion](#storage-retention-and-deletion)
- [External Processing and Integrations](#external-processing-and-integrations)
- [User Controls and Requests](#user-controls-and-requests)
- [International Transfers](#international-transfers)
- [Data Protection and Security](#data-protection-and-security)
- [Document Changes](#document-changes)
- [Contact](#contact)

## 🔎 What This Document Covers

This statement covers data handled by HoneyGain Orchestrator Client, a library used inside a consuming application. It does not define the privacy practices of the orchestrator service or consuming host.

## 🏠 Self-Hosted Deployments

The consuming host chooses where the library runs, stores settings, and sends requests. The package has no telemetry, analytics, crash-reporting, or update-check service.

## 📥 Data We Handle

### Data Provided to the Application

- Device name and orchestrator URL.
- Orchestrator API key supplied by the consuming host.

### Data Generated or Collected by the Application

- Typed account e-mail address and password returned by the orchestrator.
- Structured operation metadata when the host supplies an optional logger.

### Data Received from Integrations

The orchestrator response supplies the account credentials assigned to the requested device. The package does not inspect unrelated service data.

## 🧭 Processing and Use

The package validates settings, sends the device name and bearer API key to the configured HTTPS endpoint, and returns the assigned credentials to the host. It does not make account decisions or transmit credentials to any endpoint other than the configured orchestrator.

## 🗄️ Storage, Retention, and Deletion

`JsonSettingsStore` can write the endpoint, device name, and API key to `orchestrator-settings.json` in a host-supplied directory. The host controls directory permissions, retention, backup, and deletion. Account credentials are returned in memory and are not persisted by this package.

## 🔗 External Processing and Integrations

| Integration | Purpose | Data shared | Owner |
|-------------|---------|-------------|-------|
| Configured HoneyGain gatherers orchestrator | Account assignment | Device name and bearer API key; response credentials | External service |

## ⚙️ User Controls and Requests

The consuming host controls configuration, persistence, logging, deletion, and any request to the orchestrator. Privacy requests about the service-side account assignment must be directed to the service operator.

## 🌍 International Transfers

The package sends requests to the endpoint configured by the consuming host. The host and orchestrator operator determine where processing occurs.

## 🛡️ Data Protection and Security

The endpoint must use HTTPS. Hosts must protect API keys and returned passwords, restrict settings-file access, and avoid logging credentials. The package marks e-mail log information as sensitive and never logs the password.

## 🔄 Document Changes

This document changes when the package's data handling changes.

## 📬 Contact

For package questions, use the repository issue tracker. For account or orchestrator-service privacy questions, contact that service's operator.
