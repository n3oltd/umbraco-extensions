using Newtonsoft.Json.Linq;

namespace N3O.Umbraco.Data.Entities;

public partial class ExternalRecord {
    public void Update(JObject data) {
        Data = data;
    }
}
