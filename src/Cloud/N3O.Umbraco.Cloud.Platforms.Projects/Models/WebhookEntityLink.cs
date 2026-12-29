using System;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class WebhookEntityLink {
    public WebhookEntityLink(IEnumerable<Guid> additionalIds) {
        AdditionalIds = additionalIds;
    }

    public IEnumerable<Guid> AdditionalIds { get; }
}
