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

On a staging site the package also gives each published project its own donation button, whose ID is
the page's. Editors never set the button up. They pick one `campaign` on the `projects` container,
which every project's gifts count towards, and no button is sent until that is done and the
container is published. It must not be a giving campaign, because a project's gift is always one-off.

The button's scheme and fund dimensions come from the record, and its price from the scheme, or from
the page's `price` where the scheme has none. It carries its own offering, never saved, whose name,
picture and text are the page's `title`, `image` and `summary`. A fund dimension the record gives one
value is fixed, and one it gives several is the donor's to choose, so a scheme's price must not
depend on it. The project's `code` goes with the gift in the scheme's `projectCode` field.

The button is sent again when the page or the container is published, and when the record changes,
which reaches it as it does the search index: through an External Value property keyed on `code`. It
is turned off when the page, the container or the record is unpublished, when the record names no
scheme, and when the project can't be funded, which the log explains. When a scheme, a fund dimension
value or the campaign isn't found, the job is retried and the button stays as it was.

The platform checks a button after accepting it and doesn't tell the site when it refuses one, so the
`project` type must keep to its limits: a `title` of 100 characters, a `summary` of 200, and both
filled in with an `image`. `N3O:Projects:ButtonText` is the button's text and is required.

Published projects are also kept in a search index of their own, so a site can list them and let
visitors narrow them down. Country, theme and stipulations come from the record. The rest come
from the project's page, where it has them: `beneficiaryGroups`, a picker of who the project
helps, and the External Value properties `province`, `classification`, `peopleHelped`, `start` and
`end`, which give the region, the type, how many people it helps and how long it takes. The title,
summary, image and collections are the page's own.

Only a project whose record is published is indexed, and one whose page has `hidePage` ticked is
left out. A change to a record, being unpublished included, reaches the index through the External
Value properties that show it, so the `project` type needs at least one, keyed on `code`.
