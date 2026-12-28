# N3O.Umbraco.Sync.Extensions

Moves data and content between environments, alongside what uSync handles.

For data, a producer on one site exposes objects and a consumer on another takes them. `DataSync`
registers the pair with a shared secret, to run on demand or at an interval of at least five
minutes. Both must carry `[DataSyncProvider]` with the same identifier.

For content, a published content model marked `[SyncOnPublish]` with a server alias is sent to that
server whenever it is published. The server must use uSync's realtime publisher.
