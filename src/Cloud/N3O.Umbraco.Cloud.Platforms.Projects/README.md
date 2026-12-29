# N3O.Umbraco.Cloud.Platforms.Projects

Gives each project that donors can fund a page of its own, from the records another system sends
about it, which `N3O.Umbraco.Data` stores and `IProjectRecords` reads. A record's data has a `name`,
`fundDimensions` (`dimension1` to `dimension4`, each a list) and `schemes`, each the `id` of a
feedback scheme and a `capacity`.

Projects are `project` pages in a single `projects` container, addressed under the page picked as
`projectsPage` in the URL Settings. Each has the `code` its record is sent under, the same in every
language, and an External Value property keyed on it, which is how a changed record reaches the
page's index entry and button.

`ManageProjects` is for the site where editors look after projects. It creates each new project's
page for them to complete, and gives a published one a donation button for its record's single
scheme. The button shows the page's `title`, `summary` and `image`, takes its `price` where the
scheme has none, and counts towards the single-gift campaign picked on the container. With
`ReserveFor` set, the button asks for a project added to a basket from it to be reserved for that
long.

Projects can be kept in a search index. A site registers `ProjectDocument` for the `project` type,
or derives it, and `ProjectSearchIndexer<TDocument>`, to add fields of its own.

```json
{
  "N3O": {
    "Projects": {
      "ButtonText": "Donate",
      "CodeFieldAlias": "<the scheme's custom field that takes the project's code>",
      "ManageProjects": true,
      "ReserveFor": "<how long a project in a basket is reserved for, e.g. 01:30:00>",
      "Source": "<the name of the system that sends projects>"
    }
  }
}
```
