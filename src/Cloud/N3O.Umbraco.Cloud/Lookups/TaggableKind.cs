using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Lookups;

public class TaggableKind : NamedLookup {
    public TaggableKind(string id, string name) : base(id, name) { }
}

public class TaggableKinds : StaticLookupsCollection<TaggableKind> {
    public static readonly TaggableKind Account = new("account", "Account");
    public static readonly TaggableKind Campaign = new("campaign", "Campaign");
}
