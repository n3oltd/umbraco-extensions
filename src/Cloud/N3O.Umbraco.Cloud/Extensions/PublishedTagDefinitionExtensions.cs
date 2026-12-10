using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Models;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Extensions;

public static class PublishedTagDefinitionExtensions {
    private const string KindScopeSuffix = "Label";

    public static bool CanBeUsedOn(this PublishedTagDefinition publishedTagDefinition, TaggableKind taggableKind) {
        var restrictedTo = GetRestrictedTo(publishedTagDefinition);

        return restrictedTo.None() || restrictedTo.Contains(taggableKind.Id);
    }

    private static IReadOnlyList<string> GetRestrictedTo(PublishedTagDefinition publishedTagDefinition) {
        if (publishedTagDefinition.RestrictedTo != null) {
            return publishedTagDefinition.RestrictedTo.Select(x => x.Id).ToList();
        }

        var scopeId = publishedTagDefinition.Scope?.Id;

        if (scopeId != null && scopeId.EndsWith(KindScopeSuffix, StringComparison.Ordinal)) {
            return [scopeId[..^KindScopeSuffix.Length]];
        }

        return [];
    }
}
