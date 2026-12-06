using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Lookups;

public abstract class TagDataSource<T> : LookupsDataSource<T> where T : Tag {
    protected TagDataSource(ILookups lookups) : base(lookups) { }

    public override string Name => $"{TaggableKind.Name} Tags";
    public override string Description => $"Data source for {TaggableKind.Name.ToLowerInvariant()} tags";
    public override string Icon => "icon-tag";

    protected override string GetIcon(T tag) => "icon-tag";

    protected abstract TaggableKind TaggableKind { get; }
}