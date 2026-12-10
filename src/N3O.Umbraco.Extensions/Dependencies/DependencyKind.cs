using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Dependencies;

public class DependencyKind : Lookup {
    public DependencyKind(string id) : base(id) { }
}

public interface IDependencyKinds { }

public class DependencyKinds : DistributedLookupsCollection<DependencyKind, IDependencyKinds> { }
