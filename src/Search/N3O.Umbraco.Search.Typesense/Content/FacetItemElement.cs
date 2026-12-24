using N3O.Umbraco.Content;
using N3O.Umbraco.Search.Typesense.Lookups;
using System.Collections.Generic;

namespace N3O.Umbraco.Search.Typesense.Content;

public class FacetItemElement : UmbracoElement<FacetItemElement> {
    public FacetControl Control => GetValue(x => x.Control);
    public SearchFacetField Field => GetValue(x => x.Field);
    public string Label => GetValue(x => x.Label);
    public IEnumerable<FacetRangeItemElement> Ranges => GetNestedAs(x => x.Ranges);
    public string TagName => GetValue(x => x.TagName);
}
