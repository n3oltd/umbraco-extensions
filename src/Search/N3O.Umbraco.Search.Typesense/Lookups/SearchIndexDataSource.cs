using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Search.Typesense.Lookups;

public class SearchIndexDataSource : LookupsDataSource<SearchIndex> {
    public SearchIndexDataSource(ILookups lookups) : base(lookups) { }

    public override string Name => "Search Indexes";
    public override string Description => "Data source for search indexes";
    public override string Icon => "icon-search";

    protected override string GetIcon(SearchIndex searchIndex) => "icon-search";
}
