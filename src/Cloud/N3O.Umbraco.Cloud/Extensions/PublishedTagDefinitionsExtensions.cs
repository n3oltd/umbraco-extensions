using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Models;
using N3O.Umbraco.Extensions;
using System.Linq;

namespace N3O.Umbraco.Cloud.Extensions;

public static class PublishedTagDefinitionsExtensions {
    public static bool CanBeUsedOn(this PublishedTagDefinitions publishedTagDefinitions,
                                   string key,
                                   TaggableKind taggableKind) {
        var keyDefinitions = publishedTagDefinitions.OrEmpty(x => x.Definitions)
                                                    .Where(x => x.Keys.OrEmpty().Any(y => y.EqualsInvariant(key)))
                                                    .ToList();

        return keyDefinitions.None() || keyDefinitions.Any(x => x.CanBeUsedOn(taggableKind));
    }
}
