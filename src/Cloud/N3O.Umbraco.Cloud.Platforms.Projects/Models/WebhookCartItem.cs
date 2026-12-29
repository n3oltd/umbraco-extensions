using Newtonsoft.Json.Linq;
using System;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class WebhookCartItem {
    public WebhookCartItem(Guid id, JObject newDonation) {
        Id = id;
        NewDonation = newDonation;
    }

    public Guid Id { get; }
    public JObject NewDonation { get; }
}
