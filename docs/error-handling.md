# Error handling

| Condition | Result |
|-----------|--------|
| Null settings or client | `ArgumentNullException`. |
| Missing device name, URL, or API key | `ArgumentException` naming the parameter. |
| Non-absolute or non-HTTPS URL | `ArgumentException` naming `Url`. |
| Cancelled request | `OperationCanceledException`. |
| Malformed response body | `InvalidOperationException` with the parser exception as the inner exception. |
| Unsuccessful or incomplete response | `InvalidOperationException`. |

`JsonSettingsStore` tolerates unreadable or malformed persisted files and falls back to the supplied defaults. Write failures propagate to the caller.
