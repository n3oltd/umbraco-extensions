using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using N3O.Umbraco.Attributes;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Hosting;
using N3O.Umbraco.Mediator;
using N3O.Umbraco.Mediator.Extensions;
using N3O.Umbraco.Webhooks.Commands;
using N3O.Umbraco.Webhooks.Receivers;
using System.Threading.Tasks;

namespace N3O.Umbraco.Webhooks.Controllers;

[ApiDocument(WebhooksConstants.ApiName)]
public class WebhooksController : ApiController {
    private readonly IConfiguration _configuration;
    private readonly IMediator _mediator;

    public WebhooksController(IConfiguration configuration, IMediator mediator) {
        _configuration = configuration;
        _mediator = mediator;
    }

    [HttpGet("{hookId}")]
    [HttpGet("{hookId}/{*hookRoute}")]
    [HttpPost("{hookId}")]
    [HttpPost("{hookId}/{*hookRoute}")]
    public async Task<ActionResult> Execute(string hookId) {
        if (!IsAuthorized(hookId)) {
            return Unauthorized();
        }

        await _mediator.SendAsync<QueueWebhookCommand>();

        return Ok();
    }

    private bool IsAuthorized(string hookId) {
        var settingKey = hookId.HasValue() ? WebhookReceivers.GetSettingKey(hookId) : null;

        return settingKey.HasValue() &&
               Request.HasKey(WebhooksConstants.HttpHeaders.WebhookSecret, _configuration[settingKey]);
    }
}
