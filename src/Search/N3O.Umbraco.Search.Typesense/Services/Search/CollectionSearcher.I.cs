using N3O.Umbraco.Search.Typesense.Content;
using N3O.Umbraco.Search.Typesense.Lookups;
using N3O.Umbraco.Search.Typesense.Models;
using N3O.Umbraco.Search.Typesense.Queries;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Search.Typesense;

public interface ICollectionSearcher<TDocument> where TDocument : SearchDocument {
    Task<CollectionSearchResult<TDocument>> SearchAsync(CollectionSearchContent collectionSearch,
                                                        string queryBy,
                                                        int defaultPageSize,
                                                        SearchSortOption fallbackSort,
                                                        ParameterizedTypesenseText filter = null,
                                                        CancellationToken cancellationToken = default);
}
