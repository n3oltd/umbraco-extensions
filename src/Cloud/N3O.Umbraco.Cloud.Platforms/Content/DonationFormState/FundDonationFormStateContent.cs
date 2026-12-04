using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Giving.Allocations.Lookups;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Content;

[UmbracoContent(PlatformsConstants.DonationFormState.Fund)]
public class FundDonationFormStateContent : UmbracoContent<FundDonationFormStateContent> {
    public DonationItem DonationItem => GetValue(x => x.DonationItem);
    public IEnumerable<DonationFormParameter> LockedParameters => GetValue(x => x.LockedParameters);
    public IEnumerable<DonationFormStateSuggestedAmountElement> OneTimeSuggestedAmounts => GetNestedAs(x => x.OneTimeSuggestedAmounts);
    public IEnumerable<DonationFormStateSuggestedAmountElement> RecurringSuggestedAmounts => GetNestedAs(x => x.RecurringSuggestedAmounts);
}