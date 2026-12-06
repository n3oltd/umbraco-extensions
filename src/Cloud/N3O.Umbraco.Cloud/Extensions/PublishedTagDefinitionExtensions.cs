using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Models;
using N3O.Umbraco.Extensions;
using System.Linq;

namespace N3O.Umbraco.Cloud.Extensions;

public static class PublishedTagDefinitionExtensions {
    public static bool CanBeUsedOn(this PublishedTagDefinition publishedTagDefinition, TaggableKind taggableKind) {
        return publishedTagDefinition.AppliesTo.None() ||
               publishedTagDefinition.AppliesTo.Any(x => x.Id == taggableKind.Id);
    }
}
