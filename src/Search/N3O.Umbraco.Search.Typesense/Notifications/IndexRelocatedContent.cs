using N3O.Umbraco.Content;
using N3O.Umbraco.Lookups;
using N3O.Umbraco.Parameters;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using N3O.Umbraco.Search.Typesense.Commands;
using N3O.Umbraco.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using ContentType = N3O.Umbraco.Parameters.ContentType;

namespace N3O.Umbraco.Search.Typesense.Notifications;

public class IndexRelocatedContent : INotificationAsyncHandler<ContentPublishedNotification>,
                                     INotificationAsyncHandler<ContentUnpublishedNotification>,
                                     INotificationAsyncHandler<ContentMovedNotification>,
                                     INotificationAsyncHandler<ContentMovedToRecycleBinNotification> {
    private static readonly string UrlSettingsAlias = AliasHelper<UrlSettingsContent>.ContentTypeAlias();

    private readonly IBackgroundJob _backgroundJob;
    private readonly IContentLocator _contentLocator;
    private readonly ILookups _lookups;
    private readonly IEnumerable<ISearchIndexer> _searchIndexers;

    public IndexRelocatedContent(IBackgroundJob backgroundJob,
                                 IContentLocator contentLocator,
                                 ILookups lookups,
                                 IEnumerable<ISearchIndexer> searchIndexers) {
        _backgroundJob = backgroundJob;
        _contentLocator = contentLocator;
        _lookups = lookups;
        _searchIndexers = searchIndexers;
    }

    public Task HandleAsync(ContentPublishedNotification notification, CancellationToken cancellationToken) {
        EnqueueIndexing(notification.PublishedEntities);

        return Task.CompletedTask;
    }

    public Task HandleAsync(ContentUnpublishedNotification notification, CancellationToken cancellationToken) {
        EnqueueIndexing(notification.UnpublishedEntities);

        return Task.CompletedTask;
    }

    public Task HandleAsync(ContentMovedNotification notification, CancellationToken cancellationToken) {
        EnqueueIndexing(notification.MoveInfoCollection.Select(x => x.Entity));

        return Task.CompletedTask;
    }

    public Task HandleAsync(ContentMovedToRecycleBinNotification notification, CancellationToken cancellationToken) {
        EnqueueIndexing(notification.MoveInfoCollection.Select(x => x.Entity));

        return Task.CompletedTask;
    }

    private bool AffectsSpecialPage(IEnumerable<IContent> entities,
                                    UrlSettingsContent urlSettings,
                                    SpecialContent specialContent) {
        var pickedValue = urlSettings?.Content()
                                     .GetProperty(specialContent.UrlSettingsPropertyAlias)?
                                     .GetSourceValue()?
                                     .ToString();

        UdiParser.TryParse(pickedValue, out GuidUdi pickedUdi);

        return entities.Any(x => x.ContentType.Alias == UrlSettingsAlias ||
                                 x.ContentType.Alias == specialContent.Id ||
                                 x.Key == pickedUdi?.Guid);
    }

    private void EnqueueIndexing(IEnumerable<IContent> entities) {
        var urlSettings = _contentLocator.Single<UrlSettingsContent>();

        var contentTypeAliases = _lookups.GetAll<SpecialContent>()
                                         .Where(x => x.RelocatedContentTypeAliases.Any())
                                         .Where(x => AffectsSpecialPage(entities, urlSettings, x))
                                         .SelectMany(x => x.RelocatedContentTypeAliases)
                                         .Where(x => _searchIndexers.Any(searchIndexer => searchIndexer.CanIndex(x)))
                                         .Distinct();

        foreach (var contentTypeAlias in contentTypeAliases) {
            _backgroundJob.EnqueueCommand<IndexContentsOfTypeCommand>(m => m.Add<ContentType>(contentTypeAlias),
                                                                      contentTypeAlias);
        }
    }
}
