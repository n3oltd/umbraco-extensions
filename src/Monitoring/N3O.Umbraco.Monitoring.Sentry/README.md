# N3O.Umbraco.Monitoring.Sentry

Reports errors and traces to Sentry, with everything the log enrichers supply as tags and context.
Errors are sent from production and staging, and traces from production.

```json
{
  "Sentry": {
    "Dsn": "<from the secret store>",
    "TracesSampleRate": 0.1,
    "TracesIgnorePaths": [ "/health", "/live", "/ready", "/metrics" ]
  }
}
```

`TracesSampleRate` defaults to nought, which sends no traces. `TracesIgnorePaths` leaves out any
transaction whose name contains one of its entries, so keep them specific. Repeats of one error are
limited, and the last one sent is tagged to say so.
