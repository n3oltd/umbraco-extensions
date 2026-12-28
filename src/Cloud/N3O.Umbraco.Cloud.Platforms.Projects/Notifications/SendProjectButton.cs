using Microsoft.Extensions.Options;
using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Projects.Commands;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Parameters;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using System;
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
    private static readonly string ProjectsAlias = AliasHelper<ProjectsContent>.ContentTypeAlias();

    private readonly IBackgroundJob _backgroundJob;
    private readonly IContentHelper _contentHelper;
    private readonly ProjectsOptions _options;

    public SendProjectButton(IBackgroundJob backgroundJob,
                             IContentHelper contentHelper,
                             IOptions<ProjectsOptions> options) {
        _backgroundJob = backgroundJob;
        _contentHelper = contentHelper;
        _options = options.Value;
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
        if (_options.ManageProjects) {
            foreach (var projectKey in contents.SelectMany(GetProjectKeys).Distinct()) {
                _backgroundJob.EnqueueCommand<SendProjectButtonCommand>(m => m.Add<ContentId>(projectKey.ToString()),
                                                                        projectKey);
            }
        }

        return Task.CompletedTask;
    }

    private IEnumerable<Guid> GetProjectKeys(IContent content) {
        if (content.ContentType.Alias.EqualsInvariant(ProjectAlias)) {
            return [content.Key];
        } else if (content.ContentType.Alias.EqualsInvariant(ProjectsAlias)) {
            return _contentHelper.GetAllOfType(ProjectAlias).Where(x => x.Published).Select(x => x.Key);
        } else {
            return [];
        }
    }
}
