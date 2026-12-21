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
}
