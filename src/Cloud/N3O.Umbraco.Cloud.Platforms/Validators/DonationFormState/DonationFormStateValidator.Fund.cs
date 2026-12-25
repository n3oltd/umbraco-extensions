using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class FundDonationFormStateValidator : DonationFormStateValidator<FundDonationFormStateContent> {
    private static readonly string AllowCrowdfundingAlias = AliasHelper<OfferingContent>.PropertyAlias(x => x.AllowCrowdfunding);
    private static readonly string CustomFormStateAlias = AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.CustomFormState);
    private static readonly string LockedAmountAlias = AliasHelper<OfferingContent>.PropertyAlias(x => x.LockedAmount);
    private static readonly string LockedGiftTypeAlias = AliasHelper<OfferingContent>.PropertyAlias(x => x.LockedGiftType);
    private static readonly string OneTimeSuggestedAmountsAlias = AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.OneTimeSuggestedAmounts);
    private static readonly string RecurringSuggestedAmountsAlias = AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.RecurringSuggestedAmounts);
    private static readonly string SuggestedAmountAlias = AliasHelper<DonationFormStateSuggestedAmountElement>.PropertyAlias(x => x.Amount);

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

            ValidateLockedAmount(content, donationItem);
            ValidateLockedGiftType(content, donationItem);
        }
    }

    protected override IFundDimensionOptions GetFundDimensionOptions(ContentProperties content) {
        return GetDonationItem(content)?.FundDimensionOptions;
    }

    private DonationItem GetDonationItem(ContentProperties content) {
        return content.GetPropertyByAlias(AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.DonationItem))
                      .IfNotNull(x => ContentHelper.GetLookupValue<DonationItem>(_lookups, x));
    }

    private decimal? GetRepeatedAmount(IEnumerable<DonationFormStateSuggestedAmountElement> suggestedAmounts) {
        return suggestedAmounts.Where(x => x.Content().GetProperty(SuggestedAmountAlias)?.HasValue() == true)
                               .GroupBy(x => x.Amount)
                               .FirstOrDefault(x => x.Count() > 1)
                               ?.Key;
    }

    private bool IsInGivingCampaign(ContentProperties content) {
        var campaigns = ContentHelper.GetAllOfType(PlatformsConstants.Campaigns.RegularGiving)
                                     .Concat(ContentHelper.GetAllOfType(PlatformsConstants.Campaigns.ScheduledGiving));

        return campaigns.Any(x => x.Id == content.ParentId);
    }

    private void ValidateLockedAmount(ContentProperties content, DonationItem donationItem) {
        var property = content.GetPropertyByAlias(LockedAmountAlias);
        var amount = (decimal?) property?.Value;

        if (amount == null) {
            return;
        }

        ValidateNoCustomFormState(content, property);

        if (amount <= 0) {
            ErrorResult(property, "must be greater than zero");
        }

        if (donationItem.HasAnyLockedPrice()) {
            ErrorResult(property, "cannot be specified for an item with a locked price");
        }

        if (IsInGivingCampaign(content)) {
            ErrorResult(property, "must be left empty on an offering in a regular or scheduled giving campaign");
        }
    }

    private void ValidateLockedGiftType(ContentProperties content, DonationItem donationItem) {
        var property = content.GetPropertyByAlias(LockedGiftTypeAlias);
        var giftType = property.IfNotNull(x => ContentHelper.GetDataListValue<GiftType>(x));

        if (giftType == null) {
            return;
        }

        ValidateNoCustomFormState(content, property);

        if (!donationItem.AllowedGivingTypes.OrEmpty().Any(x => x.ToGiftType() == giftType)) {
            ErrorResult(property, $"must be a gift type {donationItem.Name} allows");
        }

        if (giftType == GiftTypes.Recurring && content.GetPropertyValueByAlias<int?>(AllowCrowdfundingAlias) == 1) {
            ErrorResult(property, "cannot be Recurring when crowdfunding is allowed");
        }
    }

    private void ValidateNoCustomFormState(ContentProperties content, IContentProperty property) {
        if (content.GetPropertyValueByAlias<string>(CustomFormStateAlias).HasValue()) {
            ErrorResult(property, "cannot be set together with a custom form state");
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
            if (donationItem.HasAnyLockedPrice()) {
                ErrorResult(property, $"{donationItem.Name} has pricing so does not allow price handles");
            }

            if (!donationItem.AllowedGivingTypes.OrEmpty().Contains(givingType)) {
                ErrorResult(property, $"{donationItem.Name} does not allow {givingType.Name.Quote()} so these price handles are not permitted");
            }

            var repeatedAmount = GetRepeatedAmount(suggestedAmounts);

            if (repeatedAmount != null) {
                ErrorResult(property, $"has the amount {repeatedAmount:0.##} listed more than once");
            }
        }
    }
}
