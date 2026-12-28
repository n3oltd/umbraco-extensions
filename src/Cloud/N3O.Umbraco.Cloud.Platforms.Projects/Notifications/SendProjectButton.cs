using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Projects.Commands;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Parameters;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Notifications;

[SkipDuringSync]
public class SendProjectButton : INotificationAsyncHandler<ContentPublishedNotification>,
                                 INotificationAsyncHandler<ContentUnpublishedNotification>,
                                 INotificationAsyncHandler<ContentMovedToRecycleBinNotification> {
    private static readonly string ProjectAlias = AliasHelper<ProjectContent>.ContentTypeAlias();

    private readonly IBackgroundJob _backgroundJob;

    public SendProjectButton(IBackgroundJob backgroundJob) {
        _backgroundJob = backgroundJob;
    }

    public Task HandleAsync(ContentPublishedNotification notification, CancellationToken cancellationToken) {
        return EnqueueAsync(notification.PublishedEntities);
    }

    public Task HandleAsync(ContentUnpublishedNotification notification, CancellationToken cancellationToken) {
        return EnqueueAsync(notification.UnpublishedEntities);
    }

    public Task HandleAsync(ContentMovedToRecycleBinNotification notification, CancellationToken cancellationToken) {
        return EnqueueAsync(notification.MoveInfoCollection.Select(x => x.Entity));
    }

    private Task EnqueueAsync(IEnumerable<IContent> contents) {
        foreach (var content in contents.Where(x => x.ContentType.Alias.EqualsInvariant(ProjectAlias))) {
            _backgroundJob.EnqueueCommand<SendProjectButtonCommand>(m => m.Add<ContentId>(content.Key.ToString()),
                                                                    content.Key);
        }

        return Task.CompletedTask;
    }
}
