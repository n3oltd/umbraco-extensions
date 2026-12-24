using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Extensions;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.Notifications;

public class CrowdfundingCampaignSaving : INotificationAsyncHandler<ContentSavingNotification> {
    private readonly ICrowdfundingCampaignChecker _checker;
    private readonly ICrowdfundingCampaignContentCopier _contentCopier;
    private readonly IContentService _contentService;
    private readonly IPropertyValidationService _propertyValidationService;

    public CrowdfundingCampaignSaving(ICrowdfundingCampaignChecker checker,
                                      ICrowdfundingCampaignContentCopier contentCopier,
                                      IContentService contentService,
                                      IPropertyValidationService propertyValidationService) {
        _checker = checker;
        _contentCopier = contentCopier;
        _contentService = contentService;
        _propertyValidationService = propertyValidationService;
    }

    public async Task HandleAsync(ContentSavingNotification notification, CancellationToken cancellationToken) {
        foreach (var content in notification.SavedEntities) {
            if (!content.IsCrowdfundingCampaign()) {
                continue;
            }

            var creating = !content.HasIdentity;
            var campaignKey = content.GetCampaignKey();

            if (campaignKey == null) {
                if (creating) {
                    notification.CancelWithError("A campaign must be selected");

                    return;
                }

                continue;
            }

            var campaignAlias = PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.Properties.Campaign;

            var campaign = _contentService.GetById(campaignKey.Value);

            if (creating || content.IsPropertyDirty(campaignAlias)) {
                var blockers = await _checker.GetBlockersAsync(campaignKey.Value, cancellationToken);

                if (blockers.HasAny()) {
                    foreach (var blocker in blockers) {
                        notification.CancelWithError(blocker);
                    }

                    return;
                }

                if (campaign == null) {
                    notification.CancelWithError("The selected campaign no longer exists");

                    return;
                }
            }

            if (campaign != null) {
                content.Name = campaign.Name;
            }

            if (creating) {
                _contentCopier.CopyFromCampaign(content, campaign);

                if (content.PublishedState == PublishedState.Publishing) {
                    AddInvalidPropertyWarnings(notification, content);
                }
            }
        }
    }

    private void AddInvalidPropertyWarnings(ContentSavingNotification notification, IContent content) {
        var validationContext = PropertyValidationContext.Empty();
        var invalidProperties = content.Properties
                                       .Where(x => !x.PropertyType.VariesByCulture() &&
                                                   !_propertyValidationService.IsPropertyValid(x, validationContext))
                                       .ToList();

        foreach (var property in invalidProperties) {
            var message = GetInvalidPropertyMessage(property);

            notification.Messages.Add(new EventMessage("Warning", message, EventMessageType.Warning));
        }
    }

    private string GetInvalidPropertyMessage(IProperty property) {
        var message = $"Property {property.PropertyType.Name.Quote()} is invalid";
        var reasons = _propertyValidationService.ValidatePropertyValue(property.PropertyType,
                                                                       property.GetValue(),
                                                                       PropertyValidationContext.Empty())
                                                .Select(x => x.ErrorMessage)
                                                .Where(x => x.HasValue())
                                                .ToList();

        if (reasons.HasAny()) {
            return $"{message}: {reasons.ToCsv(true)}";
        } else {
            return message;
        }
    }
}
