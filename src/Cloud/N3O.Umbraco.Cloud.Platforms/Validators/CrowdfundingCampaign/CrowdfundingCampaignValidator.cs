using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using System;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class CrowdfundingCampaignValidator : ContentValidator {
    public CrowdfundingCampaignValidator(IContentHelper contentHelper) : base(contentHelper) { }

    public override bool IsValidator(ContentProperties content) {
        var alias = PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.Alias;

        return content.ContentTypeAlias.EqualsInvariant(alias);
    }

    public override void Validate(ContentProperties content) {
        var campaignKey = content.GetCampaignKey();

        if (campaignKey != null && ContentHelper.AnotherCrowdfundingCampaignExistsFor(content.Id, campaignKey.Value)) {
            ErrorResult(PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.CampaignTakenError);
        }

        var allowedOfferings = ContentHelper.GetAllowedOfferings(content);

        if (!allowedOfferings.Select(x => x.OfferingId).AreItemsUnique()) {
            ErrorResult(PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.OfferingAllowedTwiceError);
        }

        var offerings = allowedOfferings.Select(x => x.Offering).ExceptNull();

        if (campaignKey != null && offerings.Any(x => !IsOfferingOf(x, campaignKey.Value))) {
            ErrorResult(PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.OfferingNotInCampaignError);
        }

        var suggestedAmounts = allowedOfferings.SelectMany(x => x.SuggestedAmounts);

        if (campaignKey != null && suggestedAmounts.Any(x => x.Amount <= 0)) {
            ErrorResult(PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.SuggestedAmountNotPositiveError);
        }
    }

    private bool IsOfferingOf(Offering offering, Guid campaignKey) {
        return Guid.TryParse(offering.CampaignId, out var campaignId) && campaignId == campaignKey;
    }
}
