using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using Typesense;

namespace N3O.Umbraco.Search.Typesense.Models;

public class CollectionSearchResult<TDocument> where TDocument : SearchDocument {
    public CollectionSearchResult(string collectionName,
                                  SearchParameters searchParameters,
                                  SearchResult<TDocument> searchResult) {
        CollectionName = collectionName;
        SearchParameters = searchParameters;
        SearchResult = searchResult;
    }

    public string CollectionName { get; }
    public SearchParameters SearchParameters { get; }
    public SearchResult<TDocument> SearchResult { get; }

    public IReadOnlyList<FacetCountHit> GetTagCounts(string tagName) {
        if (!tagName.HasValue()) {
            return [];
        }

        var prefix = SearchDocument.GetTag(tagName, null);

        return SearchResult.FacetCounts
                           .Where(x => x.FieldName == TypesenseConstants.Fields.Tags)
                           .SelectMany(x => x.Counts)
                           .Where(x => x.Value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                           .GroupBy(x => x.Value.Substring(prefix.Length),
                                    x => x.Count,
                                    StringComparer.OrdinalIgnoreCase)
                           .Where(x => x.Key.HasValue())
                           .Select(x => new FacetCountHit(x.Key, x.Sum(), x.Key))
                           .OrderByDescending(x => x.Count)
                           .ToList();
    }
}
