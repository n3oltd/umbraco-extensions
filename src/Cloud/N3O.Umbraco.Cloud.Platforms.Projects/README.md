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
project's `name`, `location` and `theme`; `stipulations`, a list; `fundDimensions`, with
`dimension1` to `dimension4` each a list of the names of the values a gift may use; and `schemes`,
each with the feedback scheme's `id` and a `capacity`, which is null when there is no limit.
Whatever else a system sends is kept, for a site to show.

On a staging site, a project's first published record creates its page, unpublished, for editors to
complete and publish. The package writes the page's `code` and never changes the page afterwards. A
page made by hand does not stop the package making its own, even with the same `code`. A page in the
recycle bin is not made again, but one deleted for good is, when its record is next sent.

Published projects are also kept in a search index of their own, so a site can list them and let
visitors narrow them down. Country, theme and stipulations come from the record. The rest come
from the project's page, where it has them: `beneficiaryGroups`, a picker of who the project
helps, and the External Value properties `province`, `classification`, `peopleHelped`, `start` and
`end`, which give the region, the type, how many people it helps and how long it takes. The title,
summary, image and collections are the page's own.

Only a project whose record is published is indexed, and one whose page has `hidePage` ticked is
left out. A change to a record, being unpublished included, reaches the index through the External
Value properties that show it, so the `project` type needs at least one, keyed on `code`.
