using N3O.Umbraco.Lookups;
using N3O.Umbraco.Search.Typesense.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Typesense;

namespace N3O.Umbraco.Search.Typesense.Lookups;

public class SearchFacetField : NamedLookup {
    private static readonly FieldType[] NumericTypes = [FieldType.Int32, FieldType.Int64, FieldType.Float];

    public SearchFacetField(CollectionInfo collection, Field field)
        : base($"{collection.Name.Base}:{field.Name}", field.Name) {
        Index = collection.Name.Base;
        RequiresTagName = field.Name == TypesenseConstants.Fields.Tags;
        SupportsRanges = field.Sort == true && NumericTypes.Contains(field.Type);
    }

    public string Index { get; }
    public bool RequiresTagName { get; }
    public bool SupportsRanges { get; }
}

public class SearchFacetFields : LookupsCollection<SearchFacetField> {
    private static readonly IReadOnlyList<string> SearchDocumentFields = typeof(SearchDocument).GetProperties()
                                                                         .Select(TypesenseField.ToSearchFieldName)
                                                                         .Except([TypesenseConstants.Fields.Tags])
                                                                         .ToList();

    protected override Task<IReadOnlyList<SearchFacetField>> LoadAllAsync(CancellationToken cancellationToken) {
        var all = TypesenseHelper.GetAllCollections().SelectMany(GetFacetFields).ToList();

        return Task.FromResult<IReadOnlyList<SearchFacetField>>(all);
    }

    private static IEnumerable<SearchFacetField> GetFacetFields(CollectionInfo collection) {
        return collection.Fields
                         .Where(x => x.Facet == true && !SearchDocumentFields.Contains(x.Name))
                         .Select(x => new SearchFacetField(collection, x));
    }
}
