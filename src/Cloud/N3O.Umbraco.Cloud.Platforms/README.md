# N3O.Umbraco.Cloud.Platforms

Gives editors the content types behind the giving platform — campaigns, offerings, cross-sells,
crowdfunding campaigns, donation form content and state, Qurbani seasons and the Zakat calculator —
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
unpublished or moved to the recycle bin. The button opens the donation form on the composition's
feedback scheme, and the editor picks nothing else for it.

- `FundDimension1` to `FundDimension4` name the external value properties that fix the gift's fund
  dimensions; a dimension with no source is left for the donor to choose. Saving is refused when a
  sourced value is not one of the scheme's options, or is empty on a scheme that allows several.
- `ContentIdCustomField` names the scheme's feedback custom field that receives the content's key.
  Saving is refused when the scheme lacks that field, or when the field is not a text field long
  enough to hold the key, because the platform rejects a custom field its scheme does not define and
  a value of the wrong type or length.
- The price is the composition's `price`, required on a scheme whose price for the content's fund
  dimensions is not locked and refused on one whose price is, because checkout accepts only the
  locked price.

`Enabled` gates the schema seeding described above, not the rest of the package. `MediaUrl` is the
absolute origin that media URLs sent to the cloud are rewritten onto, because the platform renders
them outside this site and a site-relative path would not resolve there. Left unset, it falls back
to the production base URL held in Umbraco settings content, and a site with neither raises an error
when it first has to build a media URL.
