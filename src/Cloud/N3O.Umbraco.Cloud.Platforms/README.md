# N3O.Umbraco.Cloud.Platforms

Gives editors the content types behind the giving platform — campaigns, offerings, cross-sells,
donation buttons, crowdfunding campaigns, donation form content and state, and Qurbani seasons —
and publishes what they edit to the cloud, so the front end reads it from the platform rather than
from Umbraco.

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
    "MediaUrl": "https://<the site's public origin>",
    "DonationButtons": {
      "ContentTypes": {
        "<content type alias>": {
          "ContentIdCustomField": "<feedback custom field alias>",
          "FundDimension1": "<external value property alias>",
          "FundDimension2": "<external value property alias>"
        }
      }
    }
  }
}
```

`DonationButtons` configures the donation button composition (`platformsDonationButton`), keyed by
the alias of each content type that composes it. Such content publishes its own custom donation
button when it is published, under the content's key, and deactivates the button when the content is
unpublished or moved to the recycle bin. Beside it the content type composes the donation form state
and one of its feedback, fund or sponsorship pieces, as an offering does; the button opens the
donation form on that piece's scheme or donation item, as a recurring gift when the form state's
suggested gift type is Recurring and as a one-off gift otherwise. Saving is refused without a piece,
with the Qurbani piece, or on a donation item that does not allow that gift type.

- `FundDimension1` to `FundDimension4` name the external value properties that fix the gift's fund
  dimensions. A source with a value wins over the form state's own pick for that dimension; an empty
  source leaves the form state's pick. Saving is refused when a sourced value is not one of the
  item's options, or when neither gives a value on an item that allows several.
- `ContentIdCustomField` names the scheme's feedback custom field that receives the content's key.
  Saving is refused on a button that is not a feedback, when the scheme lacks that field, or when the
  field is not a text field long enough to hold the key, because the platform rejects a custom field
  its scheme does not define and a value of the wrong type or length.
- The price is the composition's `price`, required on an item whose price for the gift's fund
  dimensions is not locked and refused on one whose price is, because checkout accepts only the
  locked price. A sponsorship takes no price.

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
