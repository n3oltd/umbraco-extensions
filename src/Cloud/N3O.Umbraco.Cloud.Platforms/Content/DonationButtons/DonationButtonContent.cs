using N3O.Umbraco.Attributes;
using N3O.Umbraco.Content;
using N3O.Umbraco.Giving.Allocations.Lookups;
using System;

namespace N3O.Umbraco.Cloud.Platforms.Content;

[UmbracoContent(PlatformsConstants.DonationButtons.CompositionAlias)]
public class DonationButtonContent : UmbracoContent<DonationButtonContent> {
    public string Name => Content().Name;
    public Guid Key => Content().Key;

    public string ButtonText => GetValue(x => x.ButtonText);
    public decimal Price => GetValue(x => x.Price);
    public FeedbackScheme Scheme => GetValue(x => x.Scheme);

    public int Quantity {
        get {
            var quantity = GetValue(x => x.Quantity);

            if (quantity < 1) {
                return 1;
            } else {
                return quantity;
            }
        }
    }
}
