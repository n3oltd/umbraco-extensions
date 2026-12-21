using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Platforms.Lookups;

public class ElementLinkAction : Lookup {
    public ElementLinkAction(string id) : base(id) { }
}

public class ElementLinkActions : StaticLookupsCollection<ElementLinkAction> {
    public static readonly ElementLinkAction Open = new("open");
}
