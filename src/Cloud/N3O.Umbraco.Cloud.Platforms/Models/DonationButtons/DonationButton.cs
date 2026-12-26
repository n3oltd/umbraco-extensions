using N3O.Umbraco.Cloud.Platforms.Clients;
using System;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class DonationButton {
    public AllocationIntentWithOptionalValueReq Allocation { get; set; }
    public Guid Id { get; set; }
    public string Name { get; set; }
    public decimal? Price { get; set; }
    public string Text { get; set; }
}
