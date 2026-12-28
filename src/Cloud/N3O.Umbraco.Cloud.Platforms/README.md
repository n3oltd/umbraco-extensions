# N3O.Umbraco.Cloud.Platforms

Gives editors the content types behind the giving platform (campaigns, offerings, cross-sells,
crowdfunding campaigns, donation forms and Qurbani seasons) and publishes what they edit to the
cloud in the background, so the front end reads it from the platform rather than from Umbraco.

It also answers element links on the site's own domain, `/e/<element>/<action>`, which open the app
where it is installed and the right page of the site where it isn't. `IElementLinkFormatter` writes
the links used within a page.

```json
{
  "Platforms": {
    "Enabled": true,
    "MediaUrl": "https://<the site's public origin>"
  }
}
```

`Enabled` has the site create the content types when it starts. `MediaUrl` is the public address the
cloud reads media from. Left unset, it is the production base URL in the Umbraco settings.
