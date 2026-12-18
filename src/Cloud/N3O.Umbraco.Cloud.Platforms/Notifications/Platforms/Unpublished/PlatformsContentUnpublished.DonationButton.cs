using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Scheduler;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace N3O.Umbraco.Cloud.Platforms.Notifications;

[SkipDuringSync]
public class DonationButtonUnpublished : CloudContentUnpublished {
    private readonly IContentTypeService _contentTypeService;

    public DonationButtonUnpublished(ICloudUrl cloudUrl,
                                     IBackgroundJob backgroundJob,
                                     IContentTypeService contentTypeService)
        : base(cloudUrl, backgroundJob) {
        _contentTypeService = contentTypeService;
    }

    protected override bool CanProcess(IContent content) {
        return content.IsDonationButton(_contentTypeService);
    }

    protected override object GetBody(IContent content) {
        var req = new CustomElementWebhookBodyReqDonationButtonReq();
        req.Id = content.Key.ToString();
        req.Action = WebhookSyncAction.Deactivate;

        return req;
    }

    protected override string HookId => PlatformsConstants.Webhooks.HookIds.DonationButtons;
}
