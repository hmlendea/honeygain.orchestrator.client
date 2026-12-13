# Security

## Trust boundaries

- The consuming host is trusted.
- The orchestrator endpoint and its responses are external input and must be validated.
- Account credentials returned by the orchestrator are sensitive.

## Mitigations

- The endpoint must be absolute with an HTTPS scheme.
- Requests use a bearer token supplied by the host.
- The API key must come from protected configuration or a secret store, never from source control.
- Returned passwords are never logged.
- The e-mail address is declared as a sensitive log field.

## Host responsibilities

The consuming host protects the API key, disposes the `HttpClient`, and decides how returned credentials are stored or used.
