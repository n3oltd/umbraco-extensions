using Microsoft.Extensions.Logging;
using N3O.Umbraco.Context;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Search.Typesense.Content;
using N3O.Umbraco.Search.Typesense.Extensions;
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
using Umbraco.Cms.Core.Services;

namespace N3O.Umbraco.Search.Typesense;

public class CollectionSearcher<TDocument> : ICollectionSearcher<TDocument> where TDocument : SearchDocument {
    private const int MaxFacetValues = 250;

    private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(3);

    private readonly ICultureAccessor _cultureAccessor;
    private readonly ILanguageService _languageService;
    private readonly ILogger<CollectionSearcher<TDocument>> _logger;
    private readonly ISearcher<TDocument> _searcher;

    public CollectionSearcher(ICultureAccessor cultureAccessor,
                              ILanguageService languageService,
                              ILogger<CollectionSearcher<TDocument>> logger,
                              ISearcher<TDocument> searcher) {
        _cultureAccessor = cultureAccessor;
        _languageService = languageService;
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
        searchParameters.FilterBy = GetFilterBy(collectionSearch, collectionName, filter);
        searchParameters.MaxFacetValues = MaxFacetValues;
        searchParameters.PerPage = collectionSearch.PageSizeDesktop ?? defaultPageSize;
        searchParameters.SortBy = GetSortBy(collectionSearch, fallbackSort, collectionInfo);

        var searchResult = await GetSearchResultAsync(collectionName, searchParameters, cancellationToken);

        return new CollectionSearchResult<TDocument>(collectionName,
                                                     searchParameters,
                                                     searchResult ?? new SearchResult<TDocument>([], 0, 0, 1, 0, 0, []),
                                                     searchResult == null);
    }

    private bool CanFacet(FacetItemElement facet, CollectionInfo collectionInfo) {
        return facet.Field?.Index == collectionInfo.Name.Base && (facet.Field.SupportsRanges || facet.Ranges.None());
    }

    private ParameterizedTypesenseText GetCultureFilter() {
        var currentCulture = _cultureAccessor.GetCulture();
        var otherCultures = _languageService.GetAllCultureCodes().ExceptWhere(x => x.EqualsInvariant(currentCulture));

        var clauseBuilder = new TypesenseClauseBuilder<TDocument>();

        clauseBuilder.NotIn(x => x.Culture, otherCultures);

        return clauseBuilder.Build();
    }

    private string GetFacetBy(CollectionSearchContent collectionSearch, CollectionInfo collectionInfo) {
        return collectionSearch.Facets
                               .Where(x => CanFacet(x, collectionInfo))
                               .SelectMany(GetFacetExpressions)
                               .ToCsv();
    }

    private IReadOnlyList<string> GetFacetExpressions(FacetItemElement facet) {
        if (facet.Ranges.None()) {
            return [facet.Field.Name];
        }

        return facet.Ranges.Select(x => {
            return FormattableString.Invariant($"{facet.Field.Name}({x.Min}..{x.Max}:[{x.Min}, {x.Max}])");
        }).ToList();
    }

    private string GetFilterBy(CollectionSearchContent collectionSearch,
                               string collectionName,
                               ParameterizedTypesenseText filter) {
        var filterBy = ParameterizedTypesenseText.Empty();

        filterBy.And(GetListingFilter(collectionSearch, collectionName));
        filterBy.And(GetCultureFilter());

        if (filter != null) {
            filterBy.And(filter);
        }

        return filterBy.ToString();
    }

    private ParameterizedTypesenseText GetListingFilter(CollectionSearchContent collectionSearch,
                                                       string collectionName) {
        if (collectionSearch.FilterTags.Any()) {
            return GetTagFilter(collectionSearch, collectionName);
        } else {
            var collectionFilter = TypesenseHelper.GetContentCollectionFilter(collectionSearch.Content().Key);

            return ParameterizedTypesenseText.Create(collectionFilter);
        }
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

                return null;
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

    private ParameterizedTypesenseText GetTagFilter(CollectionSearchContent collectionSearch, string collectionName) {
        var tagKeys = collectionSearch.FilterTags
                                      .Where(x => !x.Value.HasValue())
                                      .Select(x => SearchDocument.GetSearchableTagKey(x.Name))
                                      .ToList();
        var tags = collectionSearch.FilterTags
                                   .Where(x => x.Value.HasValue())
                                   .Select(x => SearchDocument.GetSearchableTag(x.Name, x.Value))
                                   .ToList();

        var toLiteral = TypesenseParameterConverter.GetConverter(typeof(string));

        if (tagKeys.Concat(tags).Any(x => toLiteral(x) == null)) {
            _logger.LogWarning("Listing {ContentKey} has a filter tag that cannot be expressed as a filter, " +
                               "so it lists nothing from collection {Collection}",
                               collectionSearch.Content().Key,
                               collectionName);

            return ParameterizedTypesenseText.MatchesNothing();
        }

        var clauseBuilder = new TypesenseClauseBuilder<TDocument>();

        if (collectionSearch.MatchAllFilterTags) {
            clauseBuilder.ContainsAll(x => x.SearchableTags, tags).ContainsAll(x => x.SearchableTagKeys, tagKeys);
        } else {
            clauseBuilder.Or(x => x.ContainsAny(y => y.SearchableTags, tags))
                         .Or(x => x.ContainsAny(y => y.SearchableTagKeys, tagKeys));
        }

        return clauseBuilder.Build();
    }
}
