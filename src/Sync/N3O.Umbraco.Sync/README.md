# N3O.Umbraco.Sync

Enables uSync, so Umbraco schema and content can be serialised to disk and moved between
environments.

It adds two things of its own. The first is that properties can be excluded from an import. An
`ISyncFilter` claims a content type alias and decides per property whether it should be imported,
and the filters are applied to content and media as each item is imported. That is how a property
whose value belongs to the environment — something set per site rather than authored — survives a
sync from another one instead of being overwritten.

The second is that notification handlers can be left out of an import. A handler marked
`[SkipDuringSync]` doesn't run while uSync imports a set of changes, at start-up, from its dashboard
or in a push from another environment. It does run when one item is imported on its own. uSync says
only that an import is running, not which saves belong to it, so an editor's save during an import
leaves these handlers out too.
