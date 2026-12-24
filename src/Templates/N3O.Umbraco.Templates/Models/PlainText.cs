using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;

namespace N3O.Umbraco.Templates.Models;

public class PlainText : Value {
    public PlainText(string text) {
        Text = text;
    }

    public string Text { get; }

    public string ToHtml() {
        return HtmlEncoder.Default.Encode(Text).Replace("{", "&#123;").Replace("}", "&#125;");
    }

    public override string ToString() => Text;

    protected override IEnumerable<object> GetAtomicValues() {
        yield return Text;
    }

    public static object ForModel(object model) {
        return model == null ? null : Convert(JToken.FromObject(model));
    }

    private static object Convert(JToken token) {
        if (token is JObject jObject) {
            var model = new Dictionary<string, object>(StringComparer.InvariantCultureIgnoreCase);

            foreach (var property in jObject.Properties()) {
                model[property.Name] = Convert(property.Value);
            }

            return model;
        } else if (token is JArray jArray) {
            return jArray.Select(Convert).ToList();
        } else if (token.Type == JTokenType.String) {
            var text = (string) token;

            return string.IsNullOrEmpty(text) ? text : new PlainText(text);
        } else {
            return ((JValue) token).Value;
        }
    }
}
