using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Lookups;

public class PriceSource : NamedLookup {
    public PriceSource(string id, string name) : base(id, name) { }
}

public class PriceSources : StaticLookupsCollection<PriceSource> {
    public static readonly PriceSource DonorChoice = new("donorChoice", "The scheme, when the donor gives");
    public static readonly PriceSource Page = new("page", "The page");
    public static readonly PriceSource Scheme = new("scheme", "The scheme");
}
