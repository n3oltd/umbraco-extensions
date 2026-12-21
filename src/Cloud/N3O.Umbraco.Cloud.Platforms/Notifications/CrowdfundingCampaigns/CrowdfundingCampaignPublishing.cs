using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using System;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace N3O.Umbraco.Cloud.Platforms.Notifications;

public class CrowdfundingCampaignPublishing : INotificationAsyncHandler<ContentPublishingNotification> {
    private const string NoCrowdfundingOffering = "At least one published offering of the selected campaign must " +
                                                  "allow crowdfunding";

    private readonly ICrowdfundingCampaignChecker _checker;
    private readonly IContentLocator _contentLocator;

    public CrowdfundingCampaignPublishing(ICrowdfundingCampaignChecker checker, IContentLocator contentLocator) {
        _checker = checker;
        _contentLocator = contentLocator;
    }

    public async Task HandleAsync(ContentPublishingNotification notification, CancellationToken cancellationToken) {
        foreach (var content in notification.PublishedEntities) {
            if (!content.IsCrowdfundingCampaign()) {
                continue;
            }

            var campaignKey = content.GetCampaignKey();

            if (campaignKey == null) {
                continue;
            }

            if (!HasCrowdfundingOffering(campaignKey.Value)) {
                notification.CancelWithError(NoCrowdfundingOffering);

                return;
            }

            var blockers = await _checker.GetBlockersAsync(campaignKey.Value, cancellationToken);

            if (blockers.HasAny()) {
                foreach (var blocker in blockers) {
                    notification.CancelWithError(blocker);
                }

                return;
            }
        }
    }

    private bool HasCrowdfundingOffering(Guid campaignKey) {
        var campaign = _contentLocator.ById<CampaignContent>(campaignKey);

        return campaign.OrEmpty(x => x.CrowdfundingOfferings).HasAny();
    }
}
