using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Lookups;
using N3O.Umbraco.Search.Typesense.Content;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Community.Contentment.DataEditors;
using Umbraco.Community.Contentment.Services;

namespace N3O.Umbraco.Search.Typesense.Lookups;

public class SearchFacetFieldDataSource : LookupsDataSource<SearchFacetField> {
    private static readonly string CompositionAlias = AliasHelper<CollectionSearchContent>.ContentTypeAlias();

    private readonly ILookups _lookups;
    private readonly IContentmentContentContext _contentContext;

    public SearchFacetFieldDataSource(ILookups lookups, IContentmentContentContext contentContext) : base(lookups) {
        _lookups = lookups;
        _contentContext = contentContext;
    }

    public override string Name => "Search Facet Fields";
    public override string Description => "Data source for the facet fields of a content collection's search index";
    public override string Icon => "icon-filter";

    public override IEnumerable<DataListItem> GetItems(Dictionary<string, object> config) {
        var content = _contentContext.GetCurrentContent(out var isParent);

        if (isParent || content?.ContentType.CompositionAliases.Contains(CompositionAlias, true) != true) {
            return [];
        }

        var searchIndex = content.As<CollectionSearchContent>().SearchIndex;

        if (searchIndex == null) {
            return [];
        }

        return _lookups.GetAll<SearchFacetField>()
                       .Where(x => x.Index == searchIndex.Id)
                       .Select(ToDataListItem)
                       .OrderBy(x => x.Name)
                       .ToList();
    }

    protected override string GetDescription(SearchFacetField searchFacetField) {
        if (searchFacetField.RequiresTagName) {
            return "The values of one tag: takes a tag name";
        } else if (searchFacetField.SupportsRanges) {
            return "Numeric: takes ranges";
        } else {
            return null;
        }
    }

    protected override string GetIcon(SearchFacetField searchFacetField) => "icon-filter";
}
