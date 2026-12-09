using N3O.Umbraco.Content;

namespace N3O.Umbraco.Search.Typesense.Content;

public class FacetRangeItemElement : UmbracoElement<FacetRangeItemElement> {
    public string Label => GetValue(x => x.Label);
    public int? Max =>
        Content().GetOptionalValue((FacetRangeItemElement x) => x.Max, VariationContext);
    public int? Min =>
        Content().GetOptionalValue((FacetRangeItemElement x) => x.Min, VariationContext);
}
