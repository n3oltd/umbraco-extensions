using Newtonsoft.Json.Linq;
using System.Collections.Generic;

namespace N3O.Umbraco.Data.Models;

public class WebhookExternalRecord {
    public WebhookExternalRecord(string source, string key, IEnumerable<string> previousKeys, JObject data) {
        Source = source;
        Key = key;
        PreviousKeys = previousKeys;
        Data = data;
    }

    public string Source { get; }
    public string Key { get; }
    public IEnumerable<string> PreviousKeys { get; }
    public JObject Data { get; }
}
