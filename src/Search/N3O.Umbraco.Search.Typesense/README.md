# N3O.Umbraco.Search.Typesense

Indexes content into Typesense and searches it, so a site's search runs on an index it controls.

A document type declares its own schema with attributes: `[Collection]` names the collection and its
version, `[Field]` maps a property to a field, and `[Index]` adds fields derived from one. Raise the
version when the fields change, so the index is rebuilt. `TypesenseHelper.RegisterCollectionFor`
registers a document for its content types, which are indexed when published and removed when
unpublished.

A site can derive a package's document type and indexer to add fields of its own. The derived
document has a `[Collection]` of its own and is registered in place of the package's.

Editors can tag content, and can choose what a content collection lists, its filters and its sort
choices. A site appends `CollectionSearchSchema` to its components, adds the `searchTags`
composition to the types to be tagged and `collectionSearch` to its collection type, and supplies
the sort choices as a lookup collection of `SearchSortOption`. An index can be picked for a
collection when its document has a `collection_ids` field.

```json
{
  "Typesense": {
    "ApiKey": "<from the secret store>",
    "IndexingUrl": "<optional, such as http://typesense.internal:8108>",
    "SearchApiKey": "<a search-only key>",
    "Node": "<the cluster host>",
    "Port": 443
  }
}
```

`Node` and `Port` are the public address, which browsers search over HTTPS. The site's own server
uses it too, to index and to search, unless `IndexingUrl` gives it another. Set that when the public
address allows only searches, or when the server can reach Typesense on a private network.

`SearchApiKey` is given to the browser, so it must be search-only. Each site and environment has
collections of its own, named from `N3O_SiteId` and `N3O_Environment`, and both must be set.
