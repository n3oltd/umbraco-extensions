using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using N3O.Umbraco.Webhooks.Commands;
using N3O.Umbraco.Webhooks.Models;
using System;
using Umbraco.Cms.Core.Mapping;

namespace N3O.Umbraco.Cloud.Platforms;

public class DonationButtonSender : IDonationButtonSender {
    private const string DonationButtonsWebhookId = PlatformsConstants.Webhooks.HookIds.DonationButtons;

    private readonly IBackgroundJob _backgroundJob;
    private readonly ICloudUrl _cloudUrl;
    private readonly IUmbracoMapper _mapper;

    public DonationButtonSender(IBackgroundJob backgroundJob, ICloudUrl cloudUrl, IUmbracoMapper mapper) {
        _backgroundJob = backgroundJob;
        _cloudUrl = cloudUrl;
        _mapper = mapper;
    }

    public void Deactivate(Guid id) {
        var body = new CustomElementWebhookBodyReqDonationButtonReq();
        body.Id = id.ToString();
        body.Action = WebhookSyncAction.Deactivate;

        Enqueue(body);
    }

    public void Send(DonationButton donationButton) {
        var body = _mapper.Map<DonationButton, CustomElementWebhookBodyReqDonationButtonReq>(donationButton);

        Enqueue(body);
    }

    private void Enqueue(CustomElementWebhookBodyReqDonationButtonReq body) {
        var req = new DispatchWebhookReq();
        req.Body = body;
        req.Url = _cloudUrl.ForWebhook(DonationButtonsWebhookId);

        _backgroundJob.EnqueueCommand<DispatchWebhookCommand, DispatchWebhookReq>(req, DonationButtonsWebhookId);
    }
}
