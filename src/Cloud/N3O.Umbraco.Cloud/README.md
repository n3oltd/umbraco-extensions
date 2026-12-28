# N3O.Umbraco.Cloud

Connects an Umbraco site to the N3O cloud APIs. It works out the site's subscription and data region
from environment data, and creates the HTTP clients the feature packages call through.

Reference data the cloud owns, such as countries, currencies and fund dimensions, is available
through `ILookups` like any other lookup. Files published for the subscription are served through
the site, so a browser fetches them from the site's own origin.

```json
{
  "CdnCache": {
    "MaxAge": "00:05:00",
    "NotFoundRetryInterval": "00:01:00"
  }
}
```

`MaxAge` is how long a fetched file is reused. `NotFoundRetryInterval` is how long to wait before
asking again for a file that wasn't there.
