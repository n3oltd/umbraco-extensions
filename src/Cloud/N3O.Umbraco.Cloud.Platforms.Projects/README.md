# N3O.Umbraco.Cloud.Platforms.Projects

Gives each project that donors can fund a page of its own, and reads what another system says about
that project: whether it is published, its fund dimension values, and the feedback scheme its gifts
go to.

The site supplies the document types and the package binds to them by alias: `project` is a
project's page, `projects` is the single container that holds them, and a `projectsPage` picker on
URL Settings names the page projects are listed on. A project is addressed under that page rather
than under its container. A content finder resolves those URLs and a URL provider generates them, so
a project keeps one address wherever it is linked from.

The package reads two properties of a project: `code`, its key in the other system, and `price`, a
decimal that reads as zero when an editor leaves it empty.

The record itself is an external record, kept by `N3O.Umbraco.Data` under a source name and the
project's code. The source is configuration:

```json
{
  "Projects": {
    "Source": "acme"
  }
}
```

`IProjectRecords` finds a project's record from its page and returns null when there is none. A
record that has been unpublished is still returned, marked as such, so check `IsPublished` before
offering a project. The package reads these parts of a record's data and leaves the rest to the site:

```json
{
  "name": "Village Well",
  "fundDimensions": {
    "dimension1": ["Pakistan"],
    "dimension2": ["Water"],
    "dimension3": ["Sadaqah", "Zakat"],
    "dimension4": null
  },
  "schemes": [
    { "id": "<feedback scheme ID>", "capacity": 3 }
  ]
}
```

Each dimension lists the names of the values a gift may use. A part that is missing or null reads as
an empty list, and a `capacity` of null means there is no limit. A part of the wrong type raises
rather than reading as empty, so a mistake in the other system is not mistaken for a project with
nothing to fund.

A published record for a project that has no page creates that page, unpublished, for editors to
complete and publish. The package never changes the page afterwards, and never creates pages on a
production site.
