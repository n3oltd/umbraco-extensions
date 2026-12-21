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

On a staging site, a project's first published record creates its page, unpublished, for editors to
complete and publish. The package writes the page's `code` and never changes the page afterwards. A
page made by hand does not stop the package making its own, even with the same `code`.
