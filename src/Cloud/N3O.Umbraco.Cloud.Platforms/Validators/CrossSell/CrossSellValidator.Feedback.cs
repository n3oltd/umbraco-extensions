using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using System;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class FeedbackCrossSellValidator : CrossSellValidator {
    private readonly ILookups _lookups;
    private readonly Lazy<IPriceCalculator> _priceCalculator;

    public FeedbackCrossSellValidator(IContentHelper contentHelper,
                                      ILookups lookups,
                                      IFundStructureAccessor fundStructureAccessor,
                                      Lazy<IPriceCalculator> priceCalculator)
        : base(contentHelper, lookups, fundStructureAccessor) {
        _lookups = lookups;
        _priceCalculator = priceCalculator;
    }

    protected override IFundDimensionOptions GetFundDimensionOptions(ContentProperties content) {
        return GetFeedbackScheme(content)?.FundDimensionOptions;
    }

    protected override bool HasAnyLockedPrice(ContentProperties content) {
        return GetFeedbackScheme(content).HasAnyLockedPrice();
    }

    protected override bool HasLockedPrice(ContentProperties content, IFundDimensionValues fundDimensionValues) {
        var price = _priceCalculator.Value.InBaseCurrency(GetFeedbackScheme(content)?.Pricing, fundDimensionValues);

        return price?.Locked == true;
    }

    private FeedbackScheme GetFeedbackScheme(ContentProperties content) {
        return content.GetPropertyByAlias(AliasHelper<FeedbackDonationFormStateContent>.PropertyAlias(x => x.Scheme))
                      .IfNotNull(x => ContentHelper.GetLookupValue<FeedbackScheme>(_lookups, x));
    }

    protected override string ContentTypeAlias => PlatformsConstants.CrossSells.Feedback;
}