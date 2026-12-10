using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Giving.Allocations.Lookups;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Content;

[UmbracoContent(PlatformsConstants.DonationFormState.Fund)]
public class FundDonationFormStateContent : UmbracoContent<FundDonationFormStateContent> {
    public DonationItem DonationItem => GetValue(x => x.DonationItem);
    public decimal LockedAmount => GetValue(x => x.LockedAmount);
    public GiftType LockedGiftType => GetValue(x => x.LockedGiftType);
    public IEnumerable<DonationFormStateSuggestedAmountElement> OneTimeSuggestedAmounts => GetNestedAs(x => x.OneTimeSuggestedAmounts);
    public IEnumerable<DonationFormStateSuggestedAmountElement> RecurringSuggestedAmounts => GetNestedAs(x => x.RecurringSuggestedAmounts);
}