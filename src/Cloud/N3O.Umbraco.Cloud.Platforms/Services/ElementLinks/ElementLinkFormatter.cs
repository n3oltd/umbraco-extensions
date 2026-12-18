using Microsoft.AspNetCore.WebUtilities;
using N3O.Umbraco.Cloud.Platforms.Json;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Json;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace N3O.Umbraco.Cloud.Platforms;

public class ElementLinkFormatter : IElementLinkFormatter {
    private const string Prefix = "n3o://";
    private const string StateVersion = "1";
    private const string UnreservedCharacters = "*-._";

    private readonly IJsonProvider _jsonProvider;

    public ElementLinkFormatter(IJsonProvider jsonProvider) {
        _jsonProvider = jsonProvider;
    }

    public string Format(ElementLinkCategory category,
                         ElementLinkAction action,
                         IReadOnlyDictionary<string, string> parameters = null,
                         object state = null) {
        var link = $"{Prefix}{category.Id.ToLowerInvariant()}/{action.Id.ToLowerInvariant()}";
        var query = string.Join("&", parameters.OrEmpty()
                                               .Where(x => !string.IsNullOrEmpty(x.Value))
                                               .Select(x => $"{FormEncode(x.Key)}={FormEncode(x.Value)}"));

        if (query.Length > 0) {
            link += $"?{query}";
        }

        if (state != null) {
            link += $"#{PlatformsConstants.ElementLinkFragmentKeys.State}={StateVersion}.{EncodeState(state)}";
        }

        return link;
    }

    private string EncodeState(object state) {
        var settings = _jsonProvider.GetSettings();
        settings.Formatting = Formatting.None;
        settings.NullValueHandling = NullValueHandling.Ignore;
        settings.Converters.Insert(0, new JavaScriptNumberJsonConverter());

        var json = JsonConvert.SerializeObject(state, settings);

        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(json));
    }

    private static string FormEncode(string value) {
        var encoded = new StringBuilder();

        foreach (var b in Encoding.UTF8.GetBytes(value)) {
            var c = (char) b;

            if (char.IsAsciiLetterOrDigit(c) || UnreservedCharacters.Contains(c)) {
                encoded.Append(c);
            } else if (c == ' ') {
                encoded.Append('+');
            } else {
                encoded.Append('%').Append(b.ToString("X2"));
            }
        }

        return encoded.ToString();
    }
}
