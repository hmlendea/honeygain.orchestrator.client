# Logging

## Contract

`OrchestratorOperation` defines the `AccountRetrieval`, `DeviceSettingsRetrieval`, and `DeviceSettingsAssignment` operations. `OrchestratorLogInfoKey` defines `DeviceName` and the sensitive `EmailAddress`.

## Behaviour

The optional `ILogger` records a `STARTED` line before the request and a `SUCCESS` line after a valid response. The password is never included. The e-mail address is declared sensitive so the logger can mask it.

## Failure

A failed request does not emit a client-side failure line; the raised exception is reported by the consuming host.
