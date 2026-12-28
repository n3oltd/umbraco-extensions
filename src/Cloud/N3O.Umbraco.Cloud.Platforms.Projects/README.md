# N3O.Umbraco.Cloud.Platforms.Projects

Gives each project that donors can fund a page of its own, and gives a site what another system says
about that project through `IProjectRecords`. Any system can send those records, which
`N3O.Umbraco.Data` stores. A record's data has a `name`, `fundDimensions` (`dimension1` to
`dimension4`, each a list) and `schemes`, each the `id` of a feedback scheme and a `capacity`.

Projects are `project` pages in a single `projects` container, each with the `code` its record is
sent under. They are addressed under the page picked as `projectsPage` in the URL Settings. With
`ManageProjects` on, a new project's page is created for editors to complete and publish. Leave it
off, as it is by default, on a site that only shows projects another site manages.

The site that manages projects also gives each published one its own donation button, built from its
page and its record, so editors have nothing to set up. Gifts count towards the campaign picked on
the container. `ButtonText` is the button's text and `CodeFieldAlias` the scheme's custom field that
takes the project's code.

A `code` must be the same in every language, and the `project` type needs an External Value property
keyed on it, which is how a changed record reaches the search index.

Projects can be kept in a search index. A site registers `ProjectDocument` for the `project` type,
or derives it, and `ProjectSearchIndexer<TDocument>`, to add fields of its own.

```json
{
  "N3O": {
    "Projects": {
      "ButtonText": "Donate",
      "CodeFieldAlias": "<the custom field's alias>",
      "ManageProjects": true,
      "Source": "<the name of the system that sends projects>"
    }
  }
}
```
