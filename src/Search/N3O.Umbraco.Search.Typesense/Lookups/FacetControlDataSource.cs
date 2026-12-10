using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Search.Typesense.Lookups;

public class FacetControlDataSource : LookupsDataSource<FacetControl> {
    public FacetControlDataSource(ILookups lookups) : base(lookups) { }

    public override string Name => "Facet Controls";
    public override string Description => "Data source for facet controls";
    public override string Icon => "icon-filter";

    protected override string GetIcon(FacetControl facetControl) => "icon-filter";
}
