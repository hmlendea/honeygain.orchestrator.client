# Troubleshooting

| Symptom | Probable cause | Resolution |
|---------|----------------|------------|
| `ArgumentException` for `Url` | Missing, relative, or non-HTTPS endpoint. | Supply an absolute `https://` URL. |
| `ArgumentException` for `ApiKey` | Blank credential. | Supply the orchestrator API key from protected configuration. |
| `InvalidOperationException` | Unsuccessful, incomplete, or malformed orchestrator response. | Verify the device name, API key, and endpoint. |
| Persisted settings are ignored | The JSON file is malformed or unreadable. | Delete the file and save valid settings again. |
| Restore fails with `Unsupported repository extension 'objectformat'` | Local git configuration unknown to the SDK's source-control queries. | Build and test with `-p:EnableSourceControlManagerQueries=false`. |
