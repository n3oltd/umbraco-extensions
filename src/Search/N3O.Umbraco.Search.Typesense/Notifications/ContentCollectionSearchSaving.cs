using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Search.Typesense.Content;
using N3O.Umbraco.Search.Typesense.Lookups;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Search.Typesense;

public class ContentCollectionSearchSaving : INotificationAsyncHandler<ContentSavingNotification> {
    private const string FacetsCleared = "The facets were cleared because the search index changed";

    private static readonly string CompositionAlias = AliasHelper<CollectionSearchContent>.ContentTypeAlias();
    private static readonly string FacetsAlias = AliasHelper<CollectionSearchContent>.PropertyAlias(x => x.Facets);
    private static readonly string FieldAlias = AliasHelper<FacetItemElement>.PropertyAlias(x => x.Field);
    private static readonly string SearchIndexAlias =
        AliasHelper<CollectionSearchContent>.PropertyAlias(x => x.SearchIndex);

    private readonly Lazy<IContentHelper> _contentHelper;
    private readonly IContentService _contentService;
    private readonly IContentTypeService _contentTypeService;

    public ContentCollectionSearchSaving(Lazy<IContentHelper> contentHelper,
                                         IContentService contentService,
                                         IContentTypeService contentTypeService) {
        _contentHelper = contentHelper;
        _contentService = contentService;
        _contentTypeService = contentTypeService;
    }

    public Task HandleAsync(ContentSavingNotification notification, CancellationToken cancellationToken) {
        foreach (var content in notification.SavedEntities) {
            var contentType = _contentTypeService.Get(content.ContentTypeId);

            if (contentType?.ContentTypeCompositionExists(CompositionAlias) != true) {
                continue;
            }

            var facets = GetFacets(content);

            if (facets.Count == 0) {
                continue;
            }

            var searchIndex = GetSearchIndex(content);
            var unmatchedFacets = facets.Where(x => x.Field == null || x.Field.Index != searchIndex?.Id).ToList();

            if (unmatchedFacets.Count > 0 && SearchIndexChanged(content)) {
                content.SetValue(FacetsAlias, null);

                notification.Messages.Add(new EventMessage("Warning", FacetsCleared, EventMessageType.Warning));

                continue;
            }

            var invalidField = unmatchedFacets.FirstOrDefault(x => x.Field != null || x.Content().HasValue(FieldAlias));

            if (invalidField != null) {
                notification.CancelWithError(
                    $"Choose a field from the selected search index for '{invalidField.Label}'.");

                continue;
            }

            var invalidFacet = facets.FirstOrDefault(x => x.Ranges.Any() && x.Field?.SupportsRanges == false);

            if (invalidFacet != null) {
                notification.CancelWithError(
                    $"Remove the ranges from '{invalidFacet.Label}'. Ranges require a sortable numeric field.");

                continue;
            }

            var unnamedFacet = facets.FirstOrDefault(x => x.Field?.RequiresTagName == true && !x.TagName.HasValue());

            if (unnamedFacet != null) {
                notification.CancelWithError($"Enter a tag name for '{unnamedFacet.Label}'.");
            }
        }

        return Task.CompletedTask;
    }

    private IReadOnlyList<FacetItemElement> GetFacets(IContent content) {
        var blocks = _contentHelper.Value.GetConvertedValue<BlockListPropertyValueConverter, BlockListModel>(
            content.ContentType.Alias, FacetsAlias, content.GetValue(FacetsAlias));

        return blocks?.Select(x => x.Content.As<FacetItemElement>()).ToList() ?? [];
    }

    private SearchIndex GetSearchIndex(IContent content) {
        return _contentHelper.Value.GetDataListValue<SearchIndex>(content.ContentType.Alias,
                                                                  SearchIndexAlias,
                                                                  content.GetValue(SearchIndexAlias));
    }

    private bool SearchIndexChanged(IContent content) {
        if (!content.HasIdentity) {
            return false;
        }

        var saved = _contentService.GetById(content.Id);

        return saved.GetValue<string>(SearchIndexAlias) != content.GetValue<string>(SearchIndexAlias);
    }
}
