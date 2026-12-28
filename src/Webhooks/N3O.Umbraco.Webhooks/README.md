# N3O.Umbraco.Webhooks

Sends webhooks out and receives them in.

`IWebhooks.Queue` queues an outgoing hook, which is sent in the background and retried if it fails.
Its destinations are in the Umbraco settings, with one list for production and one for every other
environment. An `IWebhookTransform` can change a body before it is sent.

An incoming hook goes to the `IWebhookReceiver` whose `[WebhookReceiver]` attribute has its
identifier. The attribute also names the setting that holds the sender's secret. A call must carry
that secret in the `N3O-Webhook-Secret` header and is refused otherwise, or while the setting is
empty.
