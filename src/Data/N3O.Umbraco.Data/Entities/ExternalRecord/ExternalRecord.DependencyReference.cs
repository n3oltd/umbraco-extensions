using N3O.Umbraco.Constants;
using N3O.Umbraco.Data.Lookups;
using N3O.Umbraco.Dependencies;

namespace N3O.Umbraco.Data.Entities;

public partial class ExternalRecord {
    public static DependencyReference GetDependencyReference(string source, string key) {
        var id = string.Join(StringSeparators.Data, source, key);

        return new DependencyReference(ExternalRecordDependencyKinds.ExternalRecord, id);
    }

    public static (string Source, string Key) ParseDependencyReference(DependencyReference reference) {
        var parts = reference.Id.Split(StringSeparators.Data);

        return (parts[0], parts[1]);
    }
}
