using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Data;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using System;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class SponsorshipDonationButtonValidator : DonationButtonValidator<SponsorshipScheme> {
    public SponsorshipDonationButtonValidator(IContentHelper contentHelper,
                                              Lazy<IExternalValues> externalValues,
                                              IFundStructureAccessor fundStructureAccessor,
                                              ILookups lookups,
                                              IOptions<DonationButtonOptions> options,
                                              Lazy<IPriceCalculator> priceCalculator)
        : base(contentHelper, externalValues, fundStructureAccessor, lookups, options, priceCalculator) { }

    protected override void ValidateItem(ContentProperties content,
                                         IContentProperty itemProperty,
                                         SponsorshipScheme item,
                                         IContentProperty priceProperty,
                                         decimal amount,
                                         IFundDimensionValues fundDimensions) {
        if (amount.IsGreaterThanZero()) {
            ErrorResult(priceProperty, "cannot be specified for a sponsorship");
        }
    }

    protected override string FormStateAlias => PlatformsConstants.DonationFormState.Sponsorship;
    protected override string ItemAlias =>
        AliasHelper<SponsorshipDonationFormStateContent>.PropertyAlias(x => x.Scheme);
}
