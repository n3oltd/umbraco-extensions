using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Content;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.Notifications;

public class UnlinkCrowdfundingCampaignOnCopy : INotificationAsyncHandler<ContentCopyingNotification> {
    public Task HandleAsync(ContentCopyingNotification notification, CancellationToken cancellationToken) {
        var allowedOfferingsAlias = AliasHelper<CrowdfundingCampaignContent>.PropertyAlias(x => x.AllowedOfferings);
        var campaignAlias = PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.Properties.Campaign;

        if (notification.Copy.IsCrowdfundingCampaign()) {
            Unlink(notification.Copy, allowedOfferingsAlias);
            Unlink(notification.Copy, campaignAlias);
        }

        return Task.CompletedTask;
    }

    private bool CanUnlink(IContent content, string alias) {
        var property = content.HasProperty(alias) ? content.Properties[alias] : null;

        return property != null && !property.PropertyType.VariesByCulture();
    }

    private void Unlink(IContent content, string alias) {
        if (CanUnlink(content, alias)) {
            content.SetValue(alias, null);
        }
    }
}
