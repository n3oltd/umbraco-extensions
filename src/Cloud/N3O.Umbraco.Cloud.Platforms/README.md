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

## Personal links

A personal link carries the person who receives it to a page personalised to them. It is any page
address on the site with an account authorization as its `a` parameter. The site exchanges the
authorization with N3O Cloud, keeps the bearer it gets back in the `PersonalLinkCookie` for as long as
the bearer lasts, and redirects to the same address without `a`. Each record the authorization names
is added to that address by ID, as `sponsorship=<id>`, so a refresh or a second tab still shows it.
Every other query parameter is kept. An authorization that has expired or isn't valid sets no cookie
and names no record.

### Parameters

A link can also carry parameters, small pieces of text its author chose, such as `year` or `source`.
They are written into the address as ordinary query parameters, replacing any of the same name that
are already there, and a page reads them from the query like any other. The package knows none of
their names. A parameter named `a`, or after a type of record, is ignored.

A parameter chooses what a page shows. It must never decide what someone may see: anyone can edit the
address, or open the link without its parameters, so a page needs a sensible default for each one. As
with any query parameter, its value is untrusted text. Turn it into the type the page expects, and
where a view has to print the text itself, print `value.WithoutTemplateSyntax()`.

### The session

Only personal links read that bearer. It doesn't sign the visitor in to the rest of the site, and never
replaces a sign-in they already have.

The authorization itself is kept for the record it names, in an `HttpOnly` cookie that ends with the
browser session; the ten kept last stay, so they never outgrow a request's headers. When the
visitor's bearer has expired, or is another account's, the page exchanges the kept authorization
again, so it goes on showing the record until the link expires. `IPersonalLinkAuthorizations` gives it
to code that sends the visitor on to another page that accepts one. Redirect to that page from the
server: a link written into the page puts the authorization within reach of the page's analytics.

### Records

`IPersonalLinkRecords` gives a view the records the address names, as models: `account`,
`sponsorship` and `beneficiary`. They are fetched with the visitor's own bearer, so an ID that
belongs to another account gives no models.

A site or package adds another type of record by implementing `IPersonalLinkRecordType`, which is
found and registered by itself:

```csharp
public class PledgePersonalLinkRecordType : IPersonalLinkRecordType {
    private readonly IPledges _pledges;

    public PledgePersonalLinkRecordType(IPledges pledges) {
        _pledges = pledges;
    }

    public async Task<IReadOnlyDictionary<string, object>> FetchModelsAsync(EntityId id,
                                                                            string bearerToken,
                                                                            CancellationToken cancellationToken = default) {
        var models = new Dictionary<string, object>();
        models["pledge"] = await _pledges.GetAsync(id, bearerToken, cancellationToken);

        return models;
    }

    public string Parameter => "pledge";
    public string ReferenceType => "PL";
}
```

`ReferenceType` is the type the authorization gives the record, `Parameter` is the query parameter that
names it, and each model is available to views and placeholders under its key. A link about a type of
record no one has registered still opens the page and signs its visitor in; the address names no record.

### When N3O Cloud can't be reached

A page waits up to five seconds for N3O Cloud. When it can't be reached, `IsUnavailableAsync` is true,
so the page can ask the visitor to try again, which a missing record is not. A link opened at such a
time is kept, and the page tries it again on each refresh.

Record values are treated as text wherever a page prints them, from a view or from a placeholder.

### Privacy

These pages are sent with `Referrer-Policy: no-referrer` and `Cache-Control: private, no-store`. A CDN
rule that caches pages whatever their headers say must leave them out. The authorization is taken off
the request before the rest of the site handles it. ASP.NET's own request log, which a site keeps
off by default, and a proxy in front of the site still see it.
