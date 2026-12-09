using N3O.Umbraco.Content;
using N3O.Umbraco.Search.Typesense.Lookups;
using System.Collections.Generic;
using Umbraco.Cms.Core.Models;

namespace N3O.Umbraco.Search.Typesense.Content;

public class CollectionSearchContent : UmbracoContent<CollectionSearchContent> {
    public Link EmptyLink => GetValue(x => x.EmptyLink);
    public string EmptyText => GetValue(x => x.EmptyText);
    public string EmptyTitle => GetValue(x => x.EmptyTitle);
    public bool? EnableTextSearch =>
        Content().GetOptionalValue((CollectionSearchContent x) => x.EnableTextSearch, VariationContext);
    public IEnumerable<FacetItemElement> Facets => GetBlockListValueAs(x => x.Facets);
    public int? PageSizeDesktop =>
        Content().GetOptionalValue((CollectionSearchContent x) => x.PageSizeDesktop, VariationContext);
    public int? PageSizePhone =>
        Content().GetOptionalValue((CollectionSearchContent x) => x.PageSizePhone, VariationContext);
    public SearchIndex SearchIndex => GetValue(x => x.SearchIndex);
    public string SearchPlaceholder => GetValue(x => x.SearchPlaceholder);
    public IReadOnlyList<SearchSortOption> SortOptions => GetValue(x => x.SortOptions);
}
