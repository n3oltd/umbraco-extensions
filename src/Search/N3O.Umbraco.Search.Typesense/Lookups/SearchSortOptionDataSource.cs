using N3O.Umbraco.Lookups;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Community.Contentment.DataEditors;

namespace N3O.Umbraco.Search.Typesense.Lookups;

public class SearchSortOptionDataSource : LookupsDataSource<SearchSortOption> {
    private readonly ILookups _lookups;

    public SearchSortOptionDataSource(ILookups lookups) : base(lookups) {
        _lookups = lookups;
    }

    public override string Name => "Search Sort Options";
    public override string Description => "Data source for search sort options";
    public override string Icon => "icon-ordered-list";

    public override IEnumerable<DataListItem> GetItems(Dictionary<string, object> config) {
        return _lookups.GetAll<SearchSortOption>().Select(ToDataListItem).ToList();
    }

    protected override string GetIcon(SearchSortOption searchSortOption) => "icon-ordered-list";
}
