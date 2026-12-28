# N3O.Umbraco.Cloud.Platforms.Projects

Gives each project that donors can fund a page of its own, and reads what another system says about
that project: whether it is published, its fund dimension values, and the feedback scheme its gifts
go to.

The site supplies the document types and the package binds to them by alias: `project` is a
project's page, `projects` is the single container that holds them, and a `projectsPage` picker on
URL Settings names the page projects are listed on. A project is addressed under that page rather
than under its container. A content finder resolves those URLs and a URL provider generates them, so
a project keeps one address wherever it is linked from.

What the other system says is an external record, kept by `N3O.Umbraco.Data` and found by the
project's `code`. `IProjectRecords` reads it from a project's page, so a site can show or offer the
project without knowing how the record is stored.

The package owns the shape of that record, so any system can send one. Its data holds the
project's `name`; `fundDimensions`, with `dimension1` to `dimension4` each a list of the names of
the values a gift may use; and `schemes`, each with the feedback scheme's `id` and a `capacity`,
which is null when there is no limit. Whatever else a system sends is kept, for a site to show
through External Value properties of its own.

Where `N3O:Projects:ManageProjects` is on, a project's first published record creates its page,
unpublished, for editors to complete and publish. The package writes the page's `code` and never
changes the page afterwards. It makes no page for a project that already has one with the same
`code`, in the recycle bin included. A page deleted for good is made again when its record is next
sent. The setting is off unless a site turns it on, so when several sites receive the same records,
one of them looks after the projects and the others only show them.

Published projects can also be kept in a search index of their own, so a site can list them and let
visitors narrow them down. `ProjectDocument` holds what every site has: the record's name and fund
dimension values, and the page's title, summary, image, address and collections. A site turns the
index on by registering it for the `project` type:

```csharp
TypesenseHelper.RegisterCollectionFor<ProjectDocument>("project");
```

A site that knows more about its projects adds its own fields. It derives a document from
`ProjectDocument` and an indexer from `ProjectSearchIndexer<TDocument>`, which fills the fields above
and leaves the site to fill its own, and registers its document instead:

```csharp
public class OurProjectDocument : ProjectDocument {
    [Field("status", FieldType.String, false, true, facet: true)]
    public string Status { get; set; }
}
```

Only a project whose record is published is indexed, and one whose page has `hidePage` ticked is
left out. A change to a record, being unpublished included, reaches the index through the External
Value properties that show it, so the `project` type needs at least one, keyed on `code`.
