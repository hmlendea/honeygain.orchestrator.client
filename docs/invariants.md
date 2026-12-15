# Invariants

- The orchestrator endpoint is always absolute and uses HTTPS.
- Account retrieval requires a non-blank device name and API key.
- Returned credentials contain a non-blank e-mail address and password.
- The account password is never logged.
- Device settings are validated before they are returned: a positive retry interval, a battery limit between 1 and 100, and no blank Wi-Fi SSIDs.
- Persisted settings use camelCase JSON and tolerate missing or malformed values.
