using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class SponsorshipDonationButtonValidator : DonationButtonValidator<SponsorshipScheme> {
    public SponsorshipDonationButtonValidator(IContentHelper contentHelper,
                                              IDonationButtonAllocationAccessor allocationAccessor,
                                              IFundStructureAccessor fundStructureAccessor,
                                              ILookups lookups)
        : base(contentHelper, allocationAccessor, fundStructureAccessor, lookups) { }

    protected override void ValidateItem(ContentProperties content,
                                         IContentProperty itemProperty,
                                         SponsorshipScheme item,
                                         IContentProperty priceProperty,
                                         decimal amount) {
        if (amount.IsGreaterThanZero()) {
            ErrorResult(priceProperty, "cannot be specified for a sponsorship");
        }
    }

    protected override string FormStateAlias => PlatformsConstants.DonationFormState.Sponsorship;
    protected override string ItemAlias =>
        AliasHelper<SponsorshipDonationFormStateContent>.PropertyAlias(x => x.Scheme);
}
