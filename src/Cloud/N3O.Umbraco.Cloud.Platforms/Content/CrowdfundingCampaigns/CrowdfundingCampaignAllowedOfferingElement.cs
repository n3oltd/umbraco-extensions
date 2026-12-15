using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Content;

[UmbracoContent(PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.AllowedOffering.Alias)]
public class CrowdfundingCampaignAllowedOfferingElement : UmbracoElement<CrowdfundingCampaignAllowedOfferingElement> {
    public Offering Offering => GetValue(x => x.Offering);

    public IEnumerable<DonationFormStateSuggestedAmountElement> SuggestedAmounts =>
        GetNestedAs(x => x.SuggestedAmounts);
}
