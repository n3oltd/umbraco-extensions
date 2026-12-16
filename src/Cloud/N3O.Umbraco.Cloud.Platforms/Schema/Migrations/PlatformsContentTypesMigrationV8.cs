using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.ContentTypes;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using DataTypeNames = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypes;
using Tabs = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Tabs;
using UmbracoSecurity = Umbraco.Cms.Core.Constants.Security;

namespace N3O.Umbraco.Cloud.Platforms;

public class PlatformsContentTypesMigrationV8 : PlatformsContentTypesMigration {
    private readonly IContentEditor _contentEditor;
    private readonly IContentHelper _contentHelper;
    private readonly IContentService _contentService;
    private readonly IContentTypeService _contentTypeService;

    public PlatformsContentTypesMigrationV8(IMigrationContext context,
                                            IContentEditor contentEditor,
                                            IContentHelper contentHelper,
                                            IContentService contentService,
                                            IContentTypeEditor contentTypeEditor,
                                            IContentTypeService contentTypeService)
        : base(context, contentTypeEditor) {
        _contentEditor = contentEditor;
        _contentHelper = contentHelper;
        _contentService = contentService;
        _contentTypeService = contentTypeService;
    }

    protected override void Migrate() {
        AddCrowdfundingCampaignAllowedOfferings();

        foreach (var crowdfundingCampaign in _contentHelper.GetCrowdfundingCampaigns()) {
            PrefillAllowedOfferings(crowdfundingCampaign);
        }

        RemoveOfferingAllowCrowdfunding();
    }

    private void AddCrowdfundingCampaignAllowedOfferings() {
        if (!Exists(PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.Alias)) {
            return;
        }

        var designer = ForExistingDocument<CrowdfundingCampaignContent>();

        designer.Tab(Tabs.CrowdfundingCampaign)
                .BlockList(x => x.AllowedOfferings)
                .DataType(DataTypeNames.AllowedOfferings);

        designer.Save();
    }

    private IReadOnlyList<IContent> GetCrowdfundingOfferings(IContent campaign) {
        var alias = PlatformsConstants.Offerings.Properties.LegacyAllowCrowdfunding;

        return _contentHelper.GetChildren(campaign)
                             .Where(x => x.Published && !x.Trashed && x.IsOffering(_contentTypeService))
                             .Where(x => x.GetValue<bool>(alias, published: true))
                             .OrderBy(x => x.SortOrder)
                             .ToList();
    }

    private string GetFailure<T>(OperationResult<T> result) where T : struct {
        return result.Success ? null : result.Result.ToString();
    }

    private bool HasAllowedOfferings(IContent crowdfundingCampaign) {
        var contentProperties = _contentHelper.GetContentProperties(crowdfundingCampaign);

        return _contentHelper.GetAllowedOfferings(contentProperties).HasAny();
    }

    private void PrefillAllowedOfferings(IContent crowdfundingCampaign) {
        var campaignKey = crowdfundingCampaign.GetCampaignKey();

        if (campaignKey == null || HasAllowedOfferings(crowdfundingCampaign)) {
            return;
        }

        var campaign = _contentService.GetById(campaignKey.Value);

        if (campaign == null) {
            return;
        }

        var offerings = GetCrowdfundingOfferings(campaign);

        if (offerings.None()) {
            return;
        }

        var allowedOfferingAlias = PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.AllowedOffering.Alias;
        var allowedOfferingsAlias = AliasHelper<CrowdfundingCampaignContent>.PropertyAlias(x => x.AllowedOfferings);
        var offeringAlias = AliasHelper<CrowdfundingCampaignAllowedOfferingElement>.PropertyAlias(x => x.Offering);

        var publisher = _contentEditor.ForExisting(crowdfundingCampaign.Key);
        var allowedOfferings = publisher.Content.BlockList(allowedOfferingsAlias);

        foreach (var offering in offerings) {
            var lookup = new Offering(offering.Key.ToString(), offering.Name, null, campaign.Key.ToString());
            var allowedOffering = allowedOfferings.Add(allowedOfferingAlias);

            allowedOffering.DataList(offeringAlias).SetLookups(lookup);
        }

        Save(crowdfundingCampaign, publisher);
    }

    private void RemoveOfferingAllowCrowdfunding() {
        var alias = PlatformsConstants.Offerings.Properties.LegacyAllowCrowdfunding;
        var offering = _contentTypeService.Get(PlatformsConstants.Offerings.CompositionAlias);

        if (!offering.PropertyTypeExists(alias)) {
            return;
        }

        offering.RemovePropertyType(alias);

        var save = _contentTypeService.UpdateAsync(offering, UmbracoSecurity.SuperUserKey);
        var attempt = save.GetAwaiter().GetResult();

        if (!attempt.Success) {
            throw new Exception($"Failed to save content type {offering.Name.Quote()}: {attempt.Result}");
        }
    }

    private void Save(IContent crowdfundingCampaign, IContentPublisher publisher) {
        var failure = crowdfundingCampaign.Published && !crowdfundingCampaign.Edited
                          ? GetFailure(publisher.SaveAndPublish())
                          : GetFailure(publisher.SaveUnpublished());

        if (failure != null) {
            Logger.LogError("Could not pre-fill the allowed offerings of crowdfunding campaign {Key}: {Reason}",
                            crowdfundingCampaign.Key,
                            failure);
        }
    }
}
