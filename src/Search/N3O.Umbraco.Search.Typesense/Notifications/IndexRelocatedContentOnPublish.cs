using N3O.Umbraco.Content;
using N3O.Umbraco.Lookups;
using N3O.Umbraco.Parameters;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using N3O.Umbraco.Search.Typesense.Commands;
using N3O.Umbraco.Utilities;
using System;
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

public class IndexRelocatedContentOnPublish :
    INotificationAsyncHandler<ContentPublishingNotification>,
    INotificationAsyncHandler<ContentPublishedNotification> {
    private const string RelocatedContentTypeAliasesKey = nameof(IndexRelocatedContentOnPublish);

    private readonly IBackgroundJob _backgroundJob;
    private readonly IContentLocator _contentLocator;
    private readonly ILookups _lookups;
    private readonly IEnumerable<ISearchIndexer> _searchIndexers;

    public IndexRelocatedContentOnPublish(IBackgroundJob backgroundJob,
                                          IContentLocator contentLocator,
                                          ILookups lookups,
                                          IEnumerable<ISearchIndexer> searchIndexers) {
        _backgroundJob = backgroundJob;
        _contentLocator = contentLocator;
        _lookups = lookups;
        _searchIndexers = searchIndexers;
    }

    public Task HandleAsync(ContentPublishingNotification notification, CancellationToken cancellationToken) {
        foreach (var content in notification.PublishedEntities) {
            if (content.ContentType.Alias == AliasHelper<UrlSettingsContent>.ContentTypeAlias()) {
                notification.State[RelocatedContentTypeAliasesKey] = GetRelocatedContentTypeAliases(content);
            }
        }

        return Task.CompletedTask;
    }

    public Task HandleAsync(ContentPublishedNotification notification, CancellationToken cancellationToken) {
        if (notification.State.TryGetValue(RelocatedContentTypeAliasesKey, out var value)) {
            foreach (var contentTypeAlias in (IReadOnlyList<string>) value) {
                _backgroundJob.EnqueueCommand<IndexContentsOfTypeCommand>(m => m.Add<ContentType>(contentTypeAlias),
                                                                          contentTypeAlias);
            }
        }

        return Task.CompletedTask;
    }

    private Guid? GetPickedId(IContent urlSettings, SpecialContent specialContent) {
        var value = urlSettings.GetValue<string>(specialContent.UrlSettingsPropertyAlias);

        if (UdiParser.TryParse(value, out GuidUdi udi)) {
            return udi.Guid;
        } else {
            return null;
        }
    }

    private IReadOnlyList<string> GetRelocatedContentTypeAliases(IContent urlSettings) {
        var publishedUrlSettings = _contentLocator.Single<UrlSettingsContent>();

        return _lookups.GetAll<SpecialContent>()
                       .Where(x => x.RelocatedContentTypeAliases.Any())
                       .Where(x => urlSettings.HasProperty(x.UrlSettingsPropertyAlias))
                       .Where(x => PickChanged(urlSettings, publishedUrlSettings, x))
                       .SelectMany(x => x.RelocatedContentTypeAliases)
                       .Where(x => _searchIndexers.Any(searchIndexer => searchIndexer.CanIndex(x)))
                       .Distinct()
                       .ToList();
    }

    private bool PickChanged(IContent urlSettings,
                             UrlSettingsContent publishedUrlSettings,
                             SpecialContent specialContent) {
        var pickedId = GetPickedId(urlSettings, specialContent);
        var publishedId = publishedUrlSettings?.GetSpecialContent(specialContent.UrlSettingsPropertyAlias)?.Key;

        return pickedId != publishedId;
    }
}
