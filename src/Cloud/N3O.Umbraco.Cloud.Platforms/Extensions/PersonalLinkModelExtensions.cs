using Newtonsoft.Json.Linq;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Extensions;

public static class PersonalLinkModelExtensions {
    private const string WordJoiner = "\u2060";

    // Keeps a value plain text when the page it is printed on is merged
    public static object WithoutTemplateSyntax(this object model) {
        if (model == null) {
            return null;
        }

        var json = JObject.FromObject(model);

        foreach (var value in json.Descendants().OfType<JValue>().Where(x => x.Type == JTokenType.String).ToList()) {
            value.Value = ((string) value.Value).Replace("{", $"{{{WordJoiner}");
        }

        return json.ToObject(model.GetType());
    }
}
