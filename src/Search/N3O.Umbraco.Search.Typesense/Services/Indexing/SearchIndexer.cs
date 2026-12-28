using N3O.Umbraco.Extensions;
using N3O.Umbraco.Search.Typesense.Attributes;
using N3O.Umbraco.Search.Typesense.Content;
using N3O.Umbraco.Search.Typesense.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Typesense;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;

namespace N3O.Umbraco.Search.Typesense;

public abstract class SearchIndexer<TContent, TDocument> : ISearchIndexer
    where TContent : IPublishedContent
    where TDocument : SearchDocument, new() {
    private readonly ITypesenseClient _typesenseClient;
    private readonly ISearchDocumentBuilder<TDocument> _searchDocumentBuilder;
    private readonly IVariationContextAccessor _variationContextAccessor;

    protected SearchIndexer(ITypesenseClient typesenseClient,
                            ISearchDocumentBuilder<TDocument> searchDocumentBuilder,
                            IVariationContextAccessor variationContextAccessor) {
        _typesenseClient = typesenseClient;
        _searchDocumentBuilder = searchDocumentBuilder;
        _variationContextAccessor = variationContextAccessor;
    }
    
    public bool CanIndex(IPublishedContent content) {
        return content is TContent && CanIndex(content.ContentType.Alias);
    }

    public bool CanIndex(string contentTypeAlias) {
        var collectionInfo = TypesenseHelper.GetCollection<TDocument>();

        return collectionInfo?.ContentTypeAliases.OrEmpty().InvariantContains(contentTypeAlias) == true;
    }

    public async Task DeleteAsync(Guid contentKey) {
        if (!_typesenseClient.HasValue()) {
            return;
        }

        var collectionInfo = TypesenseHelper.GetCollection<TDocument>();

        await _typesenseClient.DeleteDocuments(collectionInfo.Name.Resolve(), $"content_key:=`{contentKey}`");
    }

    public async Task IndexAsync(IPublishedContent content, string culture = null) {
        if (!_typesenseClient.HasValue()) {
            return;
        }

        if (culture.HasValue()) {
            _variationContextAccessor.VariationContext = new VariationContext(culture);
        }

        if (!await ShouldIndexAsync((TContent) content)) {
            if (!culture.HasValue()) {
                await DeleteAsync(content.Key);
            }

            return;
        }

        await ProcessContentAsync(_searchDocumentBuilder, (TContent) content);

        var contentTags = content.As<SearchTagsContent>().SearchableTags.Select(x => (x.Name, x.Value)).ToList();

        _searchDocumentBuilder.Set(searchDocument => {
            var tags = contentTags.Concat(GetFacetTags(searchDocument)).ToList();
            var searchableTagKeys = tags.Select(x => SearchDocument.GetSearchableTagKey(x.Name));
            var searchableTags = tags.Select(x => SearchDocument.GetSearchableTag(x.Name, x.Value));

            searchDocument.ContentKey = content.Key;
            searchDocument.Culture = culture;
            searchDocument.Id = SearchDocument.GetId(content.Key, culture);
            searchDocument.SearchableTagKeys = searchDocument.SearchableTagKeys
                                                             .OrEmpty()
                                                             .Union(searchableTagKeys)
                                                             .ToList();
            searchDocument.SearchableTags = searchDocument.SearchableTags.OrEmpty().Union(searchableTags).ToList();
        });

        var document = _searchDocumentBuilder.Build();
        var collectionInfo = TypesenseHelper.GetCollection<TDocument>();
        
        await _typesenseClient.UpsertDocument(collectionInfo.Name.Resolve(), document);
    }

    protected abstract Task ProcessContentAsync(ISearchDocumentBuilder<TDocument> builder, TContent content);

    protected virtual Task<bool> ShouldIndexAsync(TContent content) {
        return Task.FromResult(true);
    }

    private IReadOnlyList<(string Name, string Value)> GetFacetTags(TDocument searchDocument) {
        var tags = new List<(string Name, string Value)>();

        foreach (var property in typeof(TDocument).GetProperties()) {
            var attribute = property.GetCustomAttribute<FieldAttribute>();

            if (attribute?.Facet == true && property.DeclaringType != typeof(SearchDocument)) {
                var values = GetTextValues(property.GetValue(searchDocument));

                tags.AddRange(values.Where(x => x.HasValue()).Select(x => (attribute.Name, x)));
            }
        }

        return tags;
    }

    private IEnumerable<string> GetTextValues(object value) {
        if (value is string text) {
            return [text];
        } else {
            return (value as IEnumerable<string>).OrEmpty();
        }
    }
}