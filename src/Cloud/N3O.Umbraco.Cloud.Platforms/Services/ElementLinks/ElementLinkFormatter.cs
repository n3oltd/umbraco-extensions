using Microsoft.AspNetCore.WebUtilities;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Json;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace N3O.Umbraco.Cloud.Platforms;

public class ElementLinkFormatter : IElementLinkFormatter {
    private const string StateVersion = "1";

    private readonly IJsonProvider _jsonProvider;

    public ElementLinkFormatter(IJsonProvider jsonProvider) {
        _jsonProvider = jsonProvider;
    }

    public string Format(ElementLinkCategory category,
                         ElementLinkAction action,
                         IReadOnlyDictionary<string, string> parameters = null,
                         DonationLinkState state = null) {
        var link = QueryHelpers.AddQueryString($"n3o://{category.Id}/{action.Id}",
                                               parameters.OrEmpty().Where(x => x.Value.HasValue()));

        if (state.HasValue()) {
            link += $"#{PlatformsConstants.ElementLinkFragmentKeys.State}={StateVersion}.{EncodeState(state)}";
        }

        return link;
    }

    private string EncodeState(DonationLinkState state) {
        var json = _jsonProvider.SerializeObject(state, Formatting.None);

        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(json));
    }
}
