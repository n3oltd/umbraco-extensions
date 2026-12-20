using Newtonsoft.Json.Linq;

namespace N3O.Umbraco.Data.Entities;

public partial class ExternalRecord {
    public static ExternalRecord Create(string source, string key, JObject data) {
        var externalRecord = Create<ExternalRecord>(GetId(source, key));

        externalRecord.Source = source;
        externalRecord.Key = key;
        externalRecord.Data = data;
        externalRecord.IsPublished = true;

        return externalRecord;
    }
}
