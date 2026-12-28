using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Mediator;
using N3O.Umbraco.Validation;
using N3O.Umbraco.Webhooks.Commands;
using N3O.Umbraco.Webhooks.Models;
using System;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Mapping;

namespace N3O.Umbraco.Cloud.Platforms;

public class DonationButtonSender : IDonationButtonSender {
    private readonly ICloudUrl _cloudUrl;
    private readonly IUmbracoMapper _mapper;
    private readonly IMediator _mediator;
    private readonly IValidation _validation;
    private readonly IValidationHandler _validationHandler;

    public DonationButtonSender(ICloudUrl cloudUrl,
                                IUmbracoMapper mapper,
                                IMediator mediator,
                                IValidation validation,
                                IValidationHandler validationHandler) {
        _cloudUrl = cloudUrl;
        _mapper = mapper;
        _mediator = mediator;
        _validation = validation;
        _validationHandler = validationHandler;
    }

    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default) {
        var body = new CustomElementWebhookBodyReqDonationButtonReq();
        body.Id = id.ToString();
        body.Action = WebhookSyncAction.Deactivate;

        await DispatchAsync(body, cancellationToken);
    }

    public async Task SendAsync(DonationButton donationButton, CancellationToken cancellationToken = default) {
        var failures = await _validation.ValidateModelAsync(donationButton, cancellationToken: cancellationToken);

        if (failures.HasAny()) {
            _validationHandler.Handle(failures);
        }

        var body = _mapper.Map<DonationButton, CustomElementWebhookBodyReqDonationButtonReq>(donationButton);

        await DispatchAsync(body, cancellationToken);
    }

    private async Task DispatchAsync(CustomElementWebhookBodyReqDonationButtonReq body,
                                     CancellationToken cancellationToken) {
        var req = new DispatchWebhookReq();
        req.Body = body;
        req.Url = _cloudUrl.ForWebhook(PlatformsConstants.Webhooks.HookIds.DonationButtons);

        await _mediator.SendAsync<DispatchWebhookCommand, DispatchWebhookReq>(req, cancellationToken);
    }
}
