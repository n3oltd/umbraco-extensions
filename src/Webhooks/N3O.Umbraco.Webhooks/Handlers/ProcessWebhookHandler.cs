using Microsoft.Extensions.DependencyInjection;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Mediator;
using N3O.Umbraco.Webhooks.Commands;
using N3O.Umbraco.Webhooks.Models;
using N3O.Umbraco.Webhooks.Receivers;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Webhooks.Handlers;

public class ProcessWebhookHandler : IRequestHandler<ProcessWebhookCommand, WebhookPayload, None> {
    private readonly IServiceProvider _serviceProvider;

    public ProcessWebhookHandler(IServiceProvider serviceProvider) {
        _serviceProvider = serviceProvider;
    }
    
    public async Task<None> Handle(ProcessWebhookCommand req, CancellationToken cancellationToken) {
        var receiverType = WebhookReceivers.GetReceiverType(req.Model.HookId);

        if (receiverType == null) {
            throw new Exception($"No receiver found for hook ID {req.Model.HookId.Quote()}");
        }

        var receiver = (IWebhookReceiver) _serviceProvider.GetRequiredService(receiverType);

        await receiver.HandleAsync(req.Model, cancellationToken);
        
        return None.Empty;
    }
}
