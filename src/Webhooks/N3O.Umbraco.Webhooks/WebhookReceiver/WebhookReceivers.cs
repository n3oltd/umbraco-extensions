using N3O.Umbraco.Extensions;
using N3O.Umbraco.Utilities;
using N3O.Umbraco.Webhooks.Attributes;
using System;
using System.Collections.Generic;
using Umbraco.Extensions;

namespace N3O.Umbraco.Webhooks.Receivers;

public static class WebhookReceivers {
    private static readonly Dictionary<string, Type> ReceiverTypes = new(StringComparer.InvariantCultureIgnoreCase);
    private static readonly Dictionary<string, string> SecretKeys = new(StringComparer.InvariantCultureIgnoreCase);

    static WebhookReceivers() {
        var receiverTypes = OurAssemblies.GetTypes(t => t.IsConcreteClass() &&
                                                        t.ImplementsInterface<IWebhookReceiver>() &&
                                                        t.HasAttribute<WebhookReceiverAttribute>());

        foreach (var receiverType in receiverTypes) {
            var attributes = receiverType.GetCustomAttributes<WebhookReceiverAttribute>(false);

            foreach (var attribute in attributes) {
                ReceiverTypes[attribute.HookId] = receiverType;
                SecretKeys[attribute.HookId] = attribute.SecretKey;
            }
        }
    }

    public static Type GetReceiverType(string hookId) => ReceiverTypes.GetOrDefault(hookId);
    public static string GetSecretKey(string hookId) => SecretKeys.GetOrDefault(hookId);
}
