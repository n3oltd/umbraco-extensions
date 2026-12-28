# N3O.Umbraco.Extensions

The base library every other N3O Umbraco package builds on. It provides:

- the `Composer` base class, whose `RegisterAll` registers every matching type in our assemblies, so
  a package adds behaviour by declaring a type
- strongly-typed content, where a class deriving from `UmbracoContent<T>` maps onto a content type
  and is fetched through `IContentCache`
- lookups, whose values come from code, Umbraco content or a remote API behind `ILookups`
- page and block view models, money, currencies and exchange rates, and shared extension methods

`OurAssemblies.Configure` must run before anything resolves types, which `N3O.Umbraco.Cms` takes
care of. Types marked `[Experimental]` are skipped unless their dev flag is set.

Content kept in a folder outside the page tree, such as blog posts, events and vacancies, is served
under the page picked for it in the site's URL Settings.
