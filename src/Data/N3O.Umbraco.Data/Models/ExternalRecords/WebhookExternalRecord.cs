using Newtonsoft.Json.Linq;

namespace N3O.Umbraco.Data.Models;

public class WebhookExternalRecord {
    public WebhookExternalRecord(string source, string key, JObject data) {
        Source = source;
        Key = key;
        Data = data;
    }

    public string Source { get; }
    public string Key { get; }
    public JObject Data { get; }
}
