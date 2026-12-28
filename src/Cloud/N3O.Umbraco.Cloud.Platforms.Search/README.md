# N3O.Umbraco.Cloud.Platforms.Search

Connects a site's sitemap and search to content the cloud platform owns.

The campaigns and offerings published for the subscription are added to the sitemap, which is
rebuilt when one of them changes. It includes those that visitors can see and that have a page of
their own.

`IPlatformsCollectionNameResolver` gives a site the names of the search collections the platform
indexes. They belong to the subscription, so staging and production search the same ones.
