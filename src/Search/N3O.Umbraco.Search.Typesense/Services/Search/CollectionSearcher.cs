using Microsoft.Extensions.Logging;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Search.Typesense.Content;
using N3O.Umbraco.Search.Typesense.Lookups;
using N3O.Umbraco.Search.Typesense.Models;
using N3O.Umbraco.Search.Typesense.Queries;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Typesense;

namespace N3O.Umbraco.Search.Typesense;

public class CollectionSearcher<TDocument> : ICollectionSearcher<TDocument> where TDocument : SearchDocument {
    private const int MaxFacetValues = 250;

    private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(3);

    private readonly ILogger<CollectionSearcher<TDocument>> _logger;
    private readonly ISearcher<TDocument> _searcher;

    public CollectionSearcher(ILogger<CollectionSearcher<TDocument>> logger, ISearcher<TDocument> searcher) {
        _logger = logger;
        _searcher = searcher;
    }

    public async Task<CollectionSearchResult<TDocument>> SearchAsync(CollectionSearchContent collectionSearch,
                                                                     string queryBy,
                                                                     int defaultPageSize,
                                                                     SearchSortOption fallbackSort,
                                                                     ParameterizedTypesenseText filter = null,
                                                                     CancellationToken cancellationToken = default) {
        var collectionInfo = TypesenseHelper.GetCollection<TDocument>();
        var collectionName = collectionInfo.Name.Resolve();

        var searchParameters = new SearchParameters("*", queryBy);
        searchParameters.FacetBy = GetFacetBy(collectionSearch, collectionInfo);
        searchParameters.FilterBy = GetFilterBy(collectionSearch, filter);
        searchParameters.MaxFacetValues = MaxFacetValues;
        searchParameters.PerPage = collectionSearch.PageSizeDesktop ?? defaultPageSize;
        searchParameters.SortBy = GetSortBy(collectionSearch, fallbackSort, collectionInfo);

        var searchResult = await GetSearchResultAsync(collectionName, searchParameters, cancellationToken);

        return new CollectionSearchResult<TDocument>(collectionName, searchParameters, searchResult);
    }

    private bool CanFacet(FacetItemElement facet, CollectionInfo collectionInfo) {
        return facet.Field?.Index == collectionInfo.Name.Base && (facet.Field.SupportsRanges || facet.Ranges.None());
    }

    private string GetFacetBy(CollectionSearchContent collectionSearch, CollectionInfo collectionInfo) {
        return collectionSearch.Facets
                               .Where(x => CanFacet(x, collectionInfo))
                               .SelectMany(GetFacetExpressions)
                               .ToCsv();
    }

    private IEnumerable<string> GetFacetExpressions(FacetItemElement facet) {
        if (facet.Ranges.None()) {
            return [facet.Field.Name];
        }

        return facet.Ranges.Select(x => {
            return FormattableString.Invariant($"{facet.Field.Name}({x.Min}..{x.Max}:[{x.Min}, {x.Max}])");
        });
    }

    private string GetFilterBy(CollectionSearchContent collectionSearch, ParameterizedTypesenseText filter) {
        var collectionFilter = TypesenseHelper.GetContentCollectionFilter(collectionSearch.Content().Key);
        var filterBy = ParameterizedTypesenseText.Create(collectionFilter);

        if (filter != null) {
            filterBy.And(filter);
        }

        return filterBy.ToString();
    }

    private async Task<SearchResult<TDocument>> GetSearchResultAsync(string collectionName,
                                                                     SearchParameters searchParameters,
                                                                     CancellationToken cancellationToken) {
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken)) {
            timeout.CancelAfter(SearchTimeout);

            try {
                return await _searcher.SearchAsync(searchParameters, timeout.Token);
            } catch (Exception ex) when (ex is TypesenseApiException or HttpRequestException or IOException ||
                                         (ex is OperationCanceledException &&
                                          !cancellationToken.IsCancellationRequested)) {
                _logger.LogWarning(ex, "Could not search Typesense collection {Collection}", collectionName);

                return new SearchResult<TDocument>([], 0, 0, 1, 0, 0, []);
            }
        }
    }

    private string GetSortBy(CollectionSearchContent collectionSearch,
                             SearchSortOption fallbackSort,
                             CollectionInfo collectionInfo) {
        var sortableFields = collectionInfo.Fields.Where(x => x.Sort == true).Select(x => x.Name).ToList();

        return collectionSearch.SortOptions
                               .OrEmpty()
                               .Append(fallbackSort)
                               .ExceptNull()
                               .FirstOrDefault(x => sortableFields.Contains(x.Field))
                               ?.ToSortBy();
    }
}
