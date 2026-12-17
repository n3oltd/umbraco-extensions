using N3O.Umbraco.Parameters;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using N3O.Umbraco.Search.Typesense.Commands;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;

namespace N3O.Umbraco.Search.Typesense.Notifications;

public class IndexReferencingContent : INotificationAsyncHandler<ContentPublishedNotification>,
                                       INotificationAsyncHandler<ContentUnpublishedNotification>,
                                       INotificationAsyncHandler<ContentMovedToRecycleBinNotification> {
    private readonly IBackgroundJob _backgroundJob;
    private readonly IContentService _contentService;
    private readonly DataValueReferenceFactoryCollection _dataValueReferenceFactories;
    private readonly PropertyEditorCollection _propertyEditors;
    private readonly IEnumerable<ISearchIndexer> _searchIndexers;
    private readonly ITrackedReferencesService _trackedReferencesService;

    public IndexReferencingContent(IBackgroundJob backgroundJob,
                                   IContentService contentService,
                                   DataValueReferenceFactoryCollection dataValueReferenceFactories,
                                   PropertyEditorCollection propertyEditors,
                                   IEnumerable<ISearchIndexer> searchIndexers,
                                   ITrackedReferencesService trackedReferencesService) {
        _backgroundJob = backgroundJob;
        _contentService = contentService;
        _dataValueReferenceFactories = dataValueReferenceFactories;
        _propertyEditors = propertyEditors;
        _searchIndexers = searchIndexers;
        _trackedReferencesService = trackedReferencesService;
    }

    public async Task HandleAsync(ContentPublishedNotification notification, CancellationToken cancellationToken) {
        await EnqueueIndexingAsync(notification.PublishedEntities);
    }

    public async Task HandleAsync(ContentUnpublishedNotification notification, CancellationToken cancellationToken) {
        await EnqueueIndexingAsync(notification.UnpublishedEntities);
    }

    public async Task HandleAsync(ContentMovedToRecycleBinNotification notification,
                                  CancellationToken cancellationToken) {
        await EnqueueIndexingAsync(notification.MoveInfoCollection.Select(x => x.Entity));
    }

    private async Task EnqueueIndexingAsync(IEnumerable<IContent> entities) {
        var keys = entities.Select(x => x.Key).ToHashSet();
        var referencingKeys = new HashSet<Guid>();

        foreach (var key in keys) {
            referencingKeys.UnionWith(await GetReferencingKeysAsync(key));
        }

        referencingKeys.ExceptWith(keys);

        foreach (var content in _contentService.GetByIds(referencingKeys)) {
            if (_contentService.IsPathPublished(content) && PublishedValuesReference(content, keys)) {
                _backgroundJob.EnqueueCommand<IndexContentCommand>(m => m.Add<ContentId>(content.Key.ToString()),
                                                                   content.Key);
            }
        }
    }

    private async Task<IEnumerable<Guid>> GetReferencingKeysAsync(Guid key) {
        var attempt = await _trackedReferencesService.GetPagedRelationsForItemAsync(key,
                                                                                   UmbracoObjectTypes.Document,
                                                                                   0,
                                                                                   int.MaxValue,
                                                                                   false);

        return attempt.Result
                      .Items
                      .Where(x => _searchIndexers.Any(searchIndexer => searchIndexer.CanIndex(x.ContentTypeAlias)))
                      .Select(x => x.NodeKey);
    }

    private bool PublishedValuesReference(IContent content, ISet<Guid> keys) {
        foreach (var property in content.Properties) {
            if (_propertyEditors.TryGet(property.PropertyType.PropertyEditorAlias, out var propertyEditor)) {
                var publishedValues = property.Values.Select(x => x.PublishedValue);
                var references = _dataValueReferenceFactories.GetReferences(propertyEditor, publishedValues);

                if (references.Any(x => x.Udi is GuidUdi udi && keys.Contains(udi.Guid))) {
                    return true;
                }
            }
        }

        return false;
    }
}
