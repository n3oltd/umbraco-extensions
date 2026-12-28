# N3O.Umbraco.Search.Typesense

Indexes content into Typesense and searches it, so results come from an index the site controls
rather than from an external crawler.

A document type declares its own schema with attributes: `[Collection]` names the collection and its
version, `[Field]` maps a property to a Typesense field and states whether it is indexed, facetable,
sortable and so on, and `[Index]` adds further indexed fields derived from one property. The schema
is therefore a consequence of the type, and changing a field means changing the type rather than
editing anything in Typesense.

A package can bring a document type and an indexer of its own, and a site can add to them. It
derives its own document type and indexer, and registers that document instead of the package's. The
derived type inherits the declared fields and the collection's name, so the site's own fields are
indexed, filtered and sorted beside the package's. When those fields change, the derived type
declares `[Collection]` itself, with the same name and a new version. An indexer whose document
isn't registered does nothing.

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

A site can let editors tag any type of content in the back office, and can add tags of its own when
it indexes, so one index can be filtered by themes that cut across document types. An item's text
facets are tags too, under the facet's field name, so a collection chosen by tag finds an item whose
country is only a facet. Tags match whatever their capitals. They decide what a collection lists;
what a visitor filters by is a facet.

## Collection Search

A site opts in by appending `CollectionSearchSchema` to its Umbraco components and adding the
`collectionSearch` composition to its collection document type. The composition provides the
Search tab, including the index, facets, sort choices, page sizes, and empty state. A site supplies
its sort options through a lookup collection of `SearchSortOption`.

The index picker offers registered schemas with an indexed `collection_ids` string array. The
site's indexer fills that array with the content collection keys, and
`TypesenseHelper.GetContentCollectionFilter` builds the matching search filter. The facet picker
reads the selected schema. A range requires a sortable numeric facet and excludes its upper
bound. The listing layout chooses its view and browser results template.

An editor's settings can also be run as one search, so a listing's first page and the searches a
visitor makes from it agree. A collection lists either the items picked for it or everything with
any, or all, of the tags chosen for it, in the visitor's language. A site can narrow a listing
further, but not widen it. A search that fails says so, so a page can tell an outage from a
collection nothing matches.
