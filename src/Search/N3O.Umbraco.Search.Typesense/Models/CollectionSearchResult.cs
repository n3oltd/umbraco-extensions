using Typesense;

namespace N3O.Umbraco.Search.Typesense.Models;

public class CollectionSearchResult<TDocument> where TDocument : SearchDocument {
    public CollectionSearchResult(string collectionName,
                                  SearchParameters searchParameters,
                                  SearchResult<TDocument> searchResult,
                                  bool hasFailed) {
        CollectionName = collectionName;
        HasFailed = hasFailed;
        SearchParameters = searchParameters;
        SearchResult = searchResult;
    }

    public string CollectionName { get; }
    public bool HasFailed { get; }
    public SearchParameters SearchParameters { get; }
    public SearchResult<TDocument> SearchResult { get; }
}
