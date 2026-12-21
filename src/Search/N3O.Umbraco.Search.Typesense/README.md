# N3O.Umbraco.Search.Typesense

Indexes content into Typesense and searches it, so results come from an index the site controls
rather than from an external crawler.

A document type declares its own schema with attributes: `[Collection]` names the collection and its
version, `[Field]` maps a property to a Typesense field and states whether it is indexed, facetable,
sortable and so on, and `[Index]` adds further indexed fields derived from one property. The schema
is therefore a consequence of the type, and changing a field means changing the type rather than
editing anything in Typesense.

Collection names are not used as written. The name on the server is composed from the declared
name, the site id and the environment (`<name>_<siteId>_<environment>`, read from `N3O_SiteId` and
`N3O_Environment`), so several sites share one Typesense cluster and a site's staging and
production instances never share a collection. Resolving a name throws when either variable is
missing, rather than falling back to a name another site could also resolve.

Content is indexed when it is published and removed when it is unpublished or deleted, including
when the change arrives by a uSync push, since each environment maintains its own collection. It is
also indexed again when other content it uses, or data it shows from another system, changes.
Commands exist to index one item or everything of a type, which is how a site is first populated or
repaired.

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

The client is only constructed when the API key, node and port are all present; with any of them
missing it resolves as null rather than failing at startup, so a site without Typesense starts
normally and fails at the point something searches. `SearchApiKey` is the key handed to the browser
and should be search-only — `ApiKey` can write to the index. The connection is always made over
HTTPS.

## Tags

Every document can carry tags, so any index can be filtered by them. An editor adds them to content
whose document type has the `searchableTags` composition, each a name with an optional value, and
they are indexed with the content. A site's indexer can add more: `SearchableTags` holds the key and
value pairs and `SearchableTagKeys` the keys alone, built by `SearchDocument.GetSearchableTag` and
`SearchDocument.GetSearchableTagKey` so that a filter written the same way matches whatever the
original capitals and spacing. `ContainsAll` and `ContainsAny` filter for all or any of a set of
tags.

`Tags` holds each pair as it was typed, built by `SearchDocument.GetTag`, so its facet counts can be
shown to a visitor. Two spellings of one tag are two values there, each with its own count, but a
Typesense filter ignores capitals, accents and punctuation, so filtering on either finds both.

A site raises the version of its `[Collection]` before it filters on tags. A collection created
before the tag fields existed still accepts documents that carry them, but Typesense refuses a
filter on them until the collection is created again.

## Collection Search

A site opts in by appending `CollectionSearchSchema` to its Umbraco components, which also creates
the `searchableTags` composition, and adding the `collectionSearch` composition to its collection
document type. The composition provides the Search tab, including the index, facets, sort choices,
page sizes, empty state, and tags. A site supplies its sort options through a lookup collection of
`SearchSortOption`, each naming the field it sorts by and the direction.

The index picker offers registered schemas with an indexed `collection_ids` string array. The
site's indexer fills that array with the content collection keys, and
`TypesenseHelper.GetContentCollectionFilter` builds the matching search filter. The facet picker
reads the selected schema. A range requires a sortable numeric facet and excludes its upper
bound. The listing layout chooses its view and browser results template.

`ICollectionSearcher<TDocument>` runs a collection's settings as one search over the document type
the site chooses, and returns the results with the collection name and parameters a browser search
needs to carry on from them. A collection with tags lists whatever has any, or all, of them instead
of the items picked for it. The site gives the fields to query, the page size and sort to use when
the editor chose none, and any filter of its own, which can only narrow the listing. Sort options
and facets the document type can't serve are left out.

Facet counts come back in the results. An editor's ranges are searched one by one, so they may
overlap or leave gaps, and the value of each count is the range's bounds: `0..100`, `..100` or
`500..`. A range that matches nothing has no count.

When Typesense can't be reached, refuses the search or takes longer than three seconds, the results
are empty and a warning is logged, so the page still renders. A site with no Typesense settings
gets an exception, as it does from any other search.
