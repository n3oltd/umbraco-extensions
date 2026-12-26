# N3O.Umbraco.Cloud.Platforms

Gives editors the content types behind the giving platform — campaigns, offerings, cross-sells,
crowdfunding campaigns, donation form content and state, and Qurbani seasons — and publishes what
they edit to the cloud, so the front end reads it from the platform rather than from Umbraco.

Publication is event-driven. Saving, publishing, unpublishing or deleting one of these content items
raises a notification whose handler builds the corresponding request and queues it as a background
job, so an editor's save is not held up by the API call and a failed call is retried by the
scheduler rather than lost.

The content types and data types themselves are seeded by a component at startup, which audits what
is present and creates what is missing. It only runs when the feature is enabled, so a site that
does not use the platform is not given the schema.

```json
{
  "Platforms": {
    "Enabled": true,
    "MediaUrl": "https://<the site's public origin>"
  }
}
```

`Enabled` gates the schema seeding described above, not the rest of the package. `MediaUrl` is the
absolute origin that media URLs sent to the cloud are rewritten onto, because the platform renders
them outside this site and a site-relative path would not resolve there. Left unset, it falls back
to the production base URL held in Umbraco settings content, and a site with neither raises an error
when it first has to build a media URL.

## Docked donation form

A page can carry a donation form docked to the bottom of the screen, and the pages below it show the
same form until one of them sets its own. The site adds the setting to its page type and writes the
form from its layout; the package finds the page that sets it and renders the element.

## Element links

A shareable element link on the site's own domain, `/e/<element>/<action>?<parameters>`, opens the
app where it is installed. Without the app the site answers it, always with a temporary redirect
and never a 404. The redirect goes to the page the published campaigns file gives for the link's
`offering`, or for its `campaign` when it names no offering, rebased onto the site; a giving
campaign's offering goes to its campaign's page. The link rides in the fragment, percent-encoded,
as `#n3o=<element>/<action>?<parameters>`, for platforms.js to open on arrival. A link whose
campaign or offering is missing, or that names neither, goes to the Donate page with the same
fragment, and the site root when no Donate page is set. When the campaigns file can't be read, the
site answers 503, as it does for a platforms page whose file can't be read.

An element link written into a page, which platforms.js opens on click, has the form
`n3o://<category>/<action>?<parameters>#s=1.<state>`. `IElementLinkFormatter` writes it from an
`ElementLinkCategories` and `ElementLinkActions` value, the parameters (`ElementLinkParameters`
names them) and an optional `DonationLinkState`. A parameter with no value is
left out, and the state is JSON encoded as base64url.
