using N3O.Umbraco.Extensions;
using N3O.Umbraco.Json;
using N3O.Umbraco.Webhooks.Models;

namespace N3O.Umbraco.Webhooks.Extensions;

public static class WebhookPayloadExtensions {
    public static T GetBody<T>(this WebhookPayload payload, IJsonProvider jsonProvider) {
        if (payload.Body.HasValue()) {
            return jsonProvider.DeserializeObject<T>(payload.Body);
        } else {
            return default;
        }
    }
    
    public static string GetEventId(this WebhookPayload payload) {
        return payload.GetHeader(WebhooksConstants.HttpHeaders.EventId);
    }
    
    public static string GetEventType(this WebhookPayload payload) {
        return payload.GetHeader(WebhooksConstants.HttpHeaders.EventType);
    }

    public static bool HasSecret(this WebhookPayload payload, string secret) {
        var suppliedSecret = payload.GetHeader(WebhooksConstants.HttpHeaders.WebhookSecret);

        return secret.HasValue() && suppliedSecret.EqualsSecret(secret.Sha256());
    }
}
