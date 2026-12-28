# N3O.Umbraco.Cloud.Platforms.Projects

Gives each project that donors can fund a page of its own, and keeps it in step with what another
system says about that project: whether it is published, its fund dimension values and the feedback
scheme its gifts go to. Any system can send those records, which `N3O.Umbraco.Data` stores.

A project is addressed under the page projects are listed on rather than under its container, so it
keeps one address wherever it is linked from. On the site that manages projects, a new project's
page is created for editors to complete and publish.

That site also gives each published project its own donation button, built from its page and its
record, so editors have nothing to set up. Gifts count towards the campaign picked for projects.

The `project` type needs a `code` that is the same in every language, and an External Value property
keyed on it, which is how a changed record reaches the page.

Projects can be kept in a search index. A site registers `ProjectDocument` for its project type, or
derives it, and `ProjectSearchIndexer<TDocument>`, to add fields of its own.

```json
{
  "N3O": {
    "Projects": {
      "ButtonText": "Donate",
      "CodeFieldAlias": "<the scheme's custom field for the project's code>",
      "ManageProjects": true,
      "Source": "<the name of the system that sends projects>"
    }
  }
}
```
