using N3O.Umbraco.Attributes;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Notifications;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using uSync.BackOffice.Services;

namespace N3O.Umbraco.Sync;

public class SyncNotificationHandlerSkipper : INotificationHandlerSkipper {
    private readonly ISyncEventService _syncEventService;

    public SyncNotificationHandlerSkipper(ISyncEventService syncEventService) {
        _syncEventService = syncEventService;
    }

    public bool ShouldSkip<TNotification>(INotificationAsyncHandler<TNotification> handler,
                                          TNotification notification)
        where TNotification : INotification {
        if (handler.GetType().HasAttribute<SkipDuringSyncAttribute>()) {
            return _syncEventService.IsPaused ||
                   HasState(notification, uSync.BackOffice.uSync.EventStateKey) ||
                   HasState(notification, uSync.BackOffice.uSync.EventPausedKey);
        }

        return false;
    }

    private bool HasState(INotification notification, string key) {
        return notification is IStatefulNotification statefulNotification &&
               statefulNotification.State.TryGetValue(key, out var value) &&
               value is true;
    }
}
