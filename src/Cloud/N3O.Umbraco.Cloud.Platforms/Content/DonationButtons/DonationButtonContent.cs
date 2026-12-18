using N3O.Umbraco.Attributes;
using N3O.Umbraco.Content;
using System;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Cloud.Platforms.Content;

[UmbracoContent(PlatformsConstants.DonationButtons.CompositionAlias)]
public class DonationButtonContent : UmbracoContent<DonationButtonContent> {
    public override void SetContent(IPublishedContent content) {
        base.SetContent(content);

        FormState = new DonationFormStateContent();
        FormState.SetContent(content);
    }

    public override void SetVariationContext(VariationContext variationContext) {
        base.SetVariationContext(variationContext);

        FormState?.SetVariationContext(variationContext);
    }

    public string Name => Content().Name;
    public Guid Key => Content().Key;

    public string ButtonText => GetValue(x => x.ButtonText);
    public decimal Price => GetValue(x => x.Price);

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

    public DonationFormStateContent FormState { get; private set; }
}
