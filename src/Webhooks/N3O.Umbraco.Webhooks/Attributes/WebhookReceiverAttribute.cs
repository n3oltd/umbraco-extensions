using System;

namespace N3O.Umbraco.Webhooks.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
public class WebhookReceiverAttribute : Attribute {
    public WebhookReceiverAttribute(string hookId, string settingKey) {
        HookId = hookId;
        SettingKey = settingKey;
    }

    public string HookId { get; }
    public string SettingKey { get; }
}
