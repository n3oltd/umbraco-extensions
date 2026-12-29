using N3O.Umbraco.Lookups;
using N3O.Umbraco.Webhooks.Models;
using NodaTime;
using System;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class WebhookFeedback {
    public WebhookFeedback(WebhookReference reference,
                           Guid? projectId,
                           IEnumerable<WebhookCustomField> customFields,
                           LookupRes status,
                           Instant updatedAt,
                           WebhookEntityLink link) {
        Reference = reference;
        ProjectId = projectId;
        CustomFields = customFields;
        Status = status;
        UpdatedAt = updatedAt;
        Link = link;
    }

    public WebhookReference Reference { get; }
    public Guid? ProjectId { get; }
    public IEnumerable<WebhookCustomField> CustomFields { get; }
    public LookupRes Status { get; }
    public Instant UpdatedAt { get; }
    public WebhookEntityLink Link { get; }
}
