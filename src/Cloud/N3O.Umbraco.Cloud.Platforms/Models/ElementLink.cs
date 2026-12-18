using Microsoft.AspNetCore.WebUtilities;
using N3O.Umbraco.Extensions;
using System;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class ElementLink : Value {
    public const string PathSegment = "e";

    public ElementLink(string element, string action, string query) {
        Element = element;
        Action = action;
        Query = query;
    }

    public string Element { get; }
    public string Action { get; }
    public string Query { get; }

    public string GetFragment() {
        var link = Query.HasValue() ? $"{Element}/{Action}?{Query}" : $"{Element}/{Action}";

        return $"#{PlatformsConstants.ElementLinkFragmentKeys.ElementLink}={Uri.EscapeDataString(link)}";
    }

    public string GetParameter(string name) {
        if (!QueryHelpers.ParseQuery(Query).TryGetValue(name, out var values)) {
            return null;
        }

        return values.FirstOrDefault(x => x.HasValue());
    }

    public static bool IsElementLinkPath(Uri uri) {
        var segments = GetSegments(uri);

        return segments.Length > 0 && segments[0] == PathSegment;
    }

    public static ElementLink FromUri(Uri uri) {
        var segments = GetSegments(uri);

        if (segments.Length != 3 || segments[0] != PathSegment) {
            return null;
        }

        return new ElementLink(segments[1], segments[2], uri.Query.TrimStart('?'));
    }

    private static string[] GetSegments(Uri uri) {
        return uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
    }
}
