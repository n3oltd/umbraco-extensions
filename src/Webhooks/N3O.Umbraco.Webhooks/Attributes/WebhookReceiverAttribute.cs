using System;

namespace N3O.Umbraco.Webhooks.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
public class WebhookReceiverAttribute : Attribute {
    public WebhookReceiverAttribute(string hookId, string secretKey) {
        HookId = hookId;
        SecretKey = secretKey;
    }

    public string HookId { get; }
    public string SecretKey { get; }
}
