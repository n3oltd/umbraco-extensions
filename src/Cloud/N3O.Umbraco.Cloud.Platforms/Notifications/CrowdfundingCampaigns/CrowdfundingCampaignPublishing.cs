using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace N3O.Umbraco.Cloud.Platforms.Notifications;

public class CrowdfundingCampaignPublishing : INotificationAsyncHandler<ContentPublishingNotification> {
    private readonly IContentHelper _contentHelper;

    public CrowdfundingCampaignPublishing(IContentHelper contentHelper) {
        _contentHelper = contentHelper;
    }

    public Task HandleAsync(ContentPublishingNotification notification, CancellationToken cancellationToken) {
        foreach (var content in notification.PublishedEntities) {
            if (!content.IsCrowdfundingCampaign() || content.GetCampaignKey() == null) {
                continue;
            }

            var contentProperties = _contentHelper.GetContentProperties(content);
            var allowedOfferings = _contentHelper.GetAllowedOfferings(contentProperties);

            if (allowedOfferings.None()) {
                var error = PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.AllowedOfferingRequiredError;

                notification.CancelWithError(error);

                return Task.CompletedTask;
            }
        }

        return Task.CompletedTask;
    }
}
