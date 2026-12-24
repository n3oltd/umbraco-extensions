using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class PersonalLinkRecordsResult : Value {
    private PersonalLinkRecordsResult(IReadOnlyDictionary<string, object> models, bool isUnavailable) {
        Models = models;
        IsUnavailable = isUnavailable;
    }

    public IReadOnlyDictionary<string, object> Models { get; }
    public bool IsUnavailable { get; }

    protected override IEnumerable<object> GetAtomicValues() {
        yield return Models;
        yield return IsUnavailable;
    }

    public static PersonalLinkRecordsResult ForModels(IReadOnlyDictionary<string, object> models) => new(models, false);
    public static PersonalLinkRecordsResult ForNone() => new(new Dictionary<string, object>(), false);
    public static PersonalLinkRecordsResult ForUnavailable() => new(new Dictionary<string, object>(), true);
}
