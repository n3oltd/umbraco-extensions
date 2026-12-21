using N3O.Umbraco.Constants;
using N3O.Umbraco.Entities;
using Newtonsoft.Json.Linq;
using Umbraco.Extensions;

namespace N3O.Umbraco.Data.Entities;

public partial class ExternalRecord : Entity {
    public string Source { get; private set; }
    public string Key { get; private set; }
    public JObject Data { get; private set; }
    public bool IsPublished { get; private set; }

    public static EntityId GetId(string source, string key) {
        return string.Join(StringSeparators.Data, nameof(ExternalRecord), source, key).ToGuid();
    }
}
