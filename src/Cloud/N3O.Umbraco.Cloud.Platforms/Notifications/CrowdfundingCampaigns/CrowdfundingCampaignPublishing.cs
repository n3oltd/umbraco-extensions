using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using System;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace N3O.Umbraco.Cloud.Platforms.Notifications;

public class CrowdfundingCampaignPublishing : INotificationAsyncHandler<ContentPublishingNotification> {
    private const string NoCrowdfundingOffering = "At least one published offering of the selected campaign must " +
                                                  "allow crowdfunding";

    private readonly IContentHelper _contentHelper;
    private readonly IContentService _contentService;
    private readonly IContentTypeService _contentTypeService;

    public CrowdfundingCampaignPublishing(IContentHelper contentHelper,
                                          IContentService contentService,
                                          IContentTypeService contentTypeService) {
        _contentHelper = contentHelper;
        _contentService = contentService;
        _contentTypeService = contentTypeService;
    }

    public Task HandleAsync(ContentPublishingNotification notification, CancellationToken cancellationToken) {
        foreach (var content in notification.PublishedEntities) {
            if (!content.IsCrowdfundingCampaign()) {
                continue;
            }

            var campaignKey = content.GetCampaignKey();

            if (campaignKey != null && !HasCrowdfundingOffering(campaignKey.Value)) {
                notification.CancelWithError(NoCrowdfundingOffering);

                return Task.CompletedTask;
            }
        }

        return Task.CompletedTask;
    }

    private bool HasCrowdfundingOffering(Guid campaignKey) {
        var campaign = _contentService.GetById(campaignKey);

        return _contentHelper.GetCrowdfundingOfferings(_contentTypeService, campaign).HasAny();
    }
}
