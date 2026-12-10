using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class FundDonationFormStateValidator : DonationFormStateValidator<FundDonationFormStateContent> {
    private static readonly string AllowCrowdfundingAlias =
        AliasHelper<OfferingContent>.PropertyAlias(x => x.AllowCrowdfunding);

    private static readonly string CustomFormStateAlias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.CustomFormState);

    private static readonly string LockedAmountAlias =
        AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.LockedAmount);

    private static readonly string LockedGiftTypeAlias =
        AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.LockedGiftType);

    private static readonly string OneTimeSuggestedAmountsAlias = AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.OneTimeSuggestedAmounts);
    private static readonly string RecurringSuggestedAmountsAlias = AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.RecurringSuggestedAmounts);

    private readonly ILookups _lookups;

    public FundDonationFormStateValidator(IContentHelper contentHelper, ILookups lookups)
        : base(contentHelper, lookups) {
        _lookups = lookups;
    }

    public override void Validate(ContentProperties content) {
        base.Validate(content);

        var donationItem = GetDonationItem(content);

        if (donationItem != null) {
            ValidateSuggestedAmount(content, donationItem, GivingTypes.Donation, OneTimeSuggestedAmountsAlias);
            ValidateSuggestedAmount(content, donationItem, GivingTypes.RegularGiving, RecurringSuggestedAmountsAlias);
        }

        ValidateLockedAmount(content, donationItem);
        ValidateLockedGiftType(content, donationItem);
    }

    protected override IFundDimensionOptions GetFundDimensionOptions(ContentProperties content) {
        return GetDonationItem(content)?.FundDimensionOptions;
    }

    private DonationItem GetDonationItem(ContentProperties content) {
        return content.GetPropertyByAlias(AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.DonationItem))
                      .IfNotNull(x => ContentHelper.GetLookupValue<DonationItem>(_lookups, x));
    }

    private void ValidateLockable(ContentProperties content, IContentProperty property) {
        if (!content.IsComposedOf(PlatformsConstants.Offerings.CompositionAlias)) {
            ErrorResult(property, "can only be set on an offering");
        }

        var customFormState = content.GetPropertyByAlias(CustomFormStateAlias).IfNotNull(x => x.Value?.ToString());

        if (customFormState.HasValue()) {
            ErrorResult(property, "cannot be set together with a custom form state");
        }
    }

    private void ValidateLockedAmount(ContentProperties content, DonationItem donationItem) {
        var amount = content.GetPropertyValueByAlias<decimal?>(LockedAmountAlias);

        if (!amount.HasValue) {
            return;
        }

        var property = content.GetPropertyByAlias(LockedAmountAlias);

        ValidateLockable(content, property);

        if (amount <= 0) {
            ErrorResult(property, "must be greater than zero");
        } else if (donationItem.HasAnyLockedPrice() && donationItem.Pricing.Rules.HasAny()) {
            ErrorResult(property,
                        $"cannot be set as the locked price of {donationItem.Name} depends on its pricing rules");
        } else if (donationItem.HasLockedPrice() && amount != donationItem.Pricing.Price.Amount) {
            ErrorResult(property,
                        $"must be {donationItem.Pricing.Price.Amount} as {donationItem.Name} has a locked price");
        }
    }

    private void ValidateLockedGiftType(ContentProperties content, DonationItem donationItem) {
        var property = content.GetPropertyByAlias(LockedGiftTypeAlias);
        var giftType = property.IfNotNull(x => ContentHelper.GetDataListValue<GiftType>(x));

        if (giftType == null) {
            return;
        }

        ValidateLockable(content, property);

        if (donationItem != null &&
            !donationItem.AllowedGivingTypes.OrEmpty().Select(x => x.ToGiftType()).Contains(giftType)) {
            ErrorResult(property, $"must be a gift type {donationItem.Name} allows");
        }

        if (giftType == GiftTypes.Recurring && content.GetPropertyValueByAlias<int?>(AllowCrowdfundingAlias) == 1) {
            ErrorResult(content.GetPropertyByAlias(AllowCrowdfundingAlias),
                        "cannot be allowed when the gift type is locked to Recurring");
        }
    }

    private void ValidateSuggestedAmount(ContentProperties content,
                                         DonationItem donationItem,
                                         GivingType givingType,
                                         string propertyAlias) {
        var property = content.ElementsProperties.SingleOrDefault(x => x.Alias.EqualsInvariant(propertyAlias));
        var suggestedAmounts = property.IfNotNull(x => ContentHelper.GetBlockList(x))
                                       .OrEmpty()
                                       .Select(x => x.Content)
                                       .As<DonationFormStateSuggestedAmountElement>()
                                       .ToList();

        if (suggestedAmounts.HasAny()) {
            if (donationItem.Pricing?.Price?.Locked == true) {
                ErrorResult(property, $"{donationItem.Name} has pricing so does not allow price handles");
            }

            if (!donationItem.AllowedGivingTypes.OrEmpty().Contains(givingType)) {
                ErrorResult(property, $"{donationItem.Name} does not allow {givingType.Name.Quote()} so these price handles are not permitted");
            }
        }
    }
}
