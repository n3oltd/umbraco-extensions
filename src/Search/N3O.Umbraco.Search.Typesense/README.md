# N3O.Umbraco.Search.Typesense

Indexes content into Typesense and searches it, so a site's search runs on an index it controls.

A document type declares its own schema with attributes: `[Collection]` names the collection and its
version, `[Field]` maps a property to a field, and `[Index]` adds fields derived from one. Raise the
version when the fields change, so the index is rebuilt. Content is indexed when it is published and
removed when it is unpublished.

A site can derive a package's document type and indexer to add fields of its own. The derived
document has a `[Collection]` of its own and is registered in place of the package's.

Editors can tag any content, and can choose what a content collection lists, its filters and its
sort choices. For the second, a site appends `CollectionSearchSchema` to its components and adds the
`collectionSearch` composition to its collection document type.

```json
{
  "Typesense": {
    "ApiKey": "<from the secret store>",
    "SearchApiKey": "<a search-only key>",
    "Node": "<the cluster host>",
    "Port": 443
  }
}
```

`SearchApiKey` is given to the browser, so it must be search-only. Each site and environment has
collections of its own, named from `N3O_SiteId` and `N3O_Environment`, and both must be set.
