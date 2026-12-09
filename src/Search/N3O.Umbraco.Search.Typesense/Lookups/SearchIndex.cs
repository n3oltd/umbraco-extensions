using N3O.Umbraco.Lookups;
using N3O.Umbraco.Search.Typesense.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Typesense;

namespace N3O.Umbraco.Search.Typesense.Lookups;

public class SearchIndex : NamedLookup {
    public SearchIndex(CollectionInfo collection) : base(collection.Name.Base, collection.Name.Base) { }
}

public class SearchIndexes : LookupsCollection<SearchIndex> {
    protected override Task<IReadOnlyList<SearchIndex>> LoadAllAsync(CancellationToken cancellationToken) {
        var all = TypesenseHelper.GetAllCollections()
                                 .Where(x => x.Fields.Any(f => f.Name == TypesenseConstants.Fields.CollectionIds &&
                                                               f.Type == FieldType.StringArray && f.Index == true))
                                 .Select(x => new SearchIndex(x))
                                 .ToList();

        return Task.FromResult<IReadOnlyList<SearchIndex>>(all);
    }
}
