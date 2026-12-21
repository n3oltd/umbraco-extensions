using Microsoft.Extensions.Logging;
using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace N3O.Umbraco.Cloud.Platforms.Notifications;

[SkipDuringSync]
public class SyncCrowdfundingCampaignsOnOfferingPublish : INotificationAsyncHandler<ContentPublishedNotification> {
    private readonly IContentHelper _contentHelper;
    private readonly IContentService _contentService;
    private readonly IContentTypeService _contentTypeService;
    private readonly ILogger<SyncCrowdfundingCampaignsOnOfferingPublish> _logger;

    public SyncCrowdfundingCampaignsOnOfferingPublish(IContentHelper contentHelper,
                                                      IContentService contentService,
                                                      IContentTypeService contentTypeService,
                                                      ILogger<SyncCrowdfundingCampaignsOnOfferingPublish> logger) {
        _contentHelper = contentHelper;
        _contentService = contentService;
        _contentTypeService = contentTypeService;
        _logger = logger;
    }

    public Task HandleAsync(ContentPublishedNotification notification, CancellationToken cancellationToken) {
        var campaignIds = notification.PublishedEntities
                                      .Where(x => x.IsOffering(_contentTypeService))
                                      .Select(x => x.ParentId)
                                      .Distinct()
                                      .ToList();

        if (campaignIds.HasAny()) {
            var crowdfundingCampaigns = _contentHelper.GetCrowdfundingCampaigns();

            foreach (var campaignId in campaignIds) {
                var campaign = _contentService.GetById(campaignId);

                RepublishCrowdfundingCampaigns(notification, crowdfundingCampaigns, campaign);
            }
        }

        return Task.CompletedTask;
    }

    private void RepublishCrowdfundingCampaign(IContent crowdfundingCampaign, IContent campaign) {
        if (crowdfundingCampaign.GetCampaignKey() != campaign.Key) {
            return;
        }

        var saved = crowdfundingCampaign.Published && !crowdfundingCampaign.Edited
                        ? _contentService.SaveAndPublish(crowdfundingCampaign).Success
                        : _contentService.Save(crowdfundingCampaign).Success;

        if (!saved) {
            throw new Exception($"Saving crowdfunding campaign {crowdfundingCampaign.Key} did not succeed");
        }
    }

    private void RepublishCrowdfundingCampaigns(ContentPublishedNotification notification,
                                                IEnumerable<IContent> crowdfundingCampaigns,
                                                IContent campaign) {
        foreach (var crowdfundingCampaign in crowdfundingCampaigns) {
            try {
                RepublishCrowdfundingCampaign(crowdfundingCampaign, campaign);
            } catch (Exception ex) {
                _logger.LogError(ex,
                                 "Error republishing crowdfunding campaign {CrowdfundingCampaignKey} for the " +
                                 "offerings of {CampaignKey}",
                                 crowdfundingCampaign.Key,
                                 campaign.Key);

                var message = $"The crowdfunding campaign {crowdfundingCampaign.Name.Quote()} could not be updated " +
                              "from this offering";

                notification.Messages.Add(new EventMessage("Warning", message, EventMessageType.Warning));
            }
        }
    }
}
