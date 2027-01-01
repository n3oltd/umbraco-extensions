# N3O.Umbraco.Search.Typesense

Indexes a site's content into Typesense, and searches it.

A document type declares its schema with `[Collection]`, `[Field]` and `[Index]`. Raise the
collection's version when its fields change, so the index is rebuilt.
`TypesenseHelper.RegisterCollectionFor` registers it for its content types. To add fields to a
package's document, derive it and its indexer, and give it a `[Collection]` of its own.

To let editors tag content and choose what a collection lists, append `CollectionSearchSchema`, add
its `searchTags` and `collectionSearch` compositions, and supply `SearchSortOption` lookups. The
document needs a `collection_ids` field.

```json
{
  "Typesense": {
    "ApiKey": "<from the secret store>",
    "InternalUrl": "http://<private host>:8108",
    "Node": "<the public host>",
    "Port": 443,
    "SearchApiKey": "<a search-only key>"
  }
}
```

`Node` and `Port` are the public address, which browsers search over HTTPS. The site's own server
uses it too unless `InternalUrl` is set, and then sends its indexing and its searches there. Both
must lead to the same Typesense server.

`ApiKey` needs `collections:create`, `collections:delete`, `collections:get`, `documents:create`,
`documents:delete` and `documents:search`. Browsers see `SearchApiKey`.

`N3O_SiteId` and `N3O_Environment` name the collections, and both must be set.
