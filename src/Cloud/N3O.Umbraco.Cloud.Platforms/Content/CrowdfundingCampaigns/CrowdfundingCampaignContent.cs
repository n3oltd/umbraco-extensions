using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using System;
using System.Collections.Generic;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Cloud.Platforms.Content;

[UmbracoContent(PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.Alias)]
public class CrowdfundingCampaignContent : UmbracoContent<CrowdfundingCampaignContent> {
    public Guid Key => Content().Key;

    public IEnumerable<CrowdfundingCampaignAllowedOfferingElement> AllowedOfferings =>
        GetNestedAs(x => x.AllowedOfferings);

    public Campaign Campaign => GetValue(x => x.Campaign);
    public string ContentSyncStamp => GetValue(x => x.ContentSyncStamp);
}
