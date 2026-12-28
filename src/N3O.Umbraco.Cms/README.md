# N3O.Umbraco.Cms

The host entry point for a site built on these packages. `UmbracoCms.Run<TStartup>` builds the host
and starts Umbraco with the back office, website and Delivery API.

The prefix passed to `Run` decides which assemblies are searched for composers, content models and
lookups. A site whose own assemblies don't begin with it still starts, but none of theirs are found.

A site's `CmsStartup` can override `ConfigureEndpoints`, `ConfigureMiddleware` and
`ConfigureStaticFiles`. Readiness is served on `/healthz` and liveness on `/livez`. A static file
requested with its current version, as `asp-append-version` writes it, is cached for a year.
