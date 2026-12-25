using N3O.Umbraco.Webhooks.Models;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Webhooks.Receivers;

public abstract class WebhookReceiver : IWebhookReceiver {
    public Task HandleAsync(WebhookPayload payload, CancellationToken cancellationToken) {
        return ProcessAsync(payload, cancellationToken);
    }

    protected abstract Task ProcessAsync(WebhookPayload payload, CancellationToken cancellationToken);
}
