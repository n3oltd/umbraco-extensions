namespace N3O.Umbraco.Dependencies;

public class DependencyReference : Value {
    public DependencyReference(DependencyKind kind, string id) {
        Kind = kind;
        Id = id;
    }

    public DependencyKind Kind { get; }
    public string Id { get; }
}
