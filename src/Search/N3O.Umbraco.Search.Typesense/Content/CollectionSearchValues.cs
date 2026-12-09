using N3O.Umbraco.Content;
using System;
using System.Linq.Expressions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Search.Typesense.Content;

public static class CollectionSearchValues {
    public static TValue? GetOptionalValue<TContent, TValue>(this IPublishedElement content,
                                                             Expression<Func<TContent, TValue?>> expression,
                                                             VariationContext context)
        where TValue : struct {
        var property = content.GetProperty(AliasHelper<TContent>.PropertyAlias(expression));
        var culture = context?.Culture;
        var segment = context?.Segment;

        if (property?.HasValue(culture, segment) == true && property.GetValue(culture, segment) is TValue value) {
            return value;
        }

        return null;
    }
}
