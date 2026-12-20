using Newtonsoft.Json.Linq;

namespace N3O.Umbraco.Data.Entities;

public partial class ExternalRecord {
    public void Publish(JObject data) {
        Data = data;
        IsPublished = true;
    }
}
