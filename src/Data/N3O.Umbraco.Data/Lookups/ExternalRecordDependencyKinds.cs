using N3O.Umbraco.Dependencies;

namespace N3O.Umbraco.Data.Lookups;

public class ExternalRecordDependencyKinds : IDependencyKinds {
    public static readonly DependencyKind ExternalRecord = new("externalRecord");
}
