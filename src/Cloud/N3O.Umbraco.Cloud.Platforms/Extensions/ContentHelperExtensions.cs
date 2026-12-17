using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using System;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.Extensions;

public static class ContentHelperExtensions {
    public static bool AnotherCrowdfundingCampaignExistsFor(this IContentHelper contentHelper,
                                                            Guid crowdfundingCampaignKey,
                                                            Guid campaignKey) {
        return contentHelper.GetCrowdfundingCampaigns()
                            .Any(x => x.Key != crowdfundingCampaignKey && x.GetCampaignKey() == campaignKey);
    }

    public static IReadOnlyList<IContent> GetCrowdfundingCampaigns(this IContentHelper contentHelper) {
        return contentHelper.GetAllOfType(PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.Alias)
                            .Where(x => !x.Trashed)
                            .ToList();
    }

    public static IReadOnlyList<IContent> GetCrowdfundingOfferings(this IContentHelper contentHelper,
                                                                   IContentTypeService contentTypeService,
                                                                   IContent campaign) {
        if (campaign == null) {
            return [];
        }

        var alias = AliasHelper<OfferingContent>.PropertyAlias(x => x.AllowCrowdfunding);

        return contentHelper.GetChildren(campaign)
                            .Where(x => x.Published && !x.Trashed && x.IsOffering(contentTypeService))
                            .Where(x => x.GetValue<bool>(alias, published: true))
                            .OrderBy(x => x.SortOrder)
                            .ToList();
    }
}
