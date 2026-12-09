using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Search.Typesense.Lookups;

public class FacetControl : NamedLookup {
    public FacetControl(string id, string name) : base(id, name) { }
}

public class FacetControls : StaticLookupsCollection<FacetControl> {
    public static readonly FacetControl Chips = new("chips", "Chips");
    public static readonly FacetControl Dropdown = new("dropdown", "Dropdown");
}
