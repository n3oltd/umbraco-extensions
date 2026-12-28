using N3O.Umbraco.Cloud.Platforms.Clients;
using System;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class DonationButton : Value {
    public DonationButton(Guid id,
                          string name,
                          string text,
                          AllocationIntentWithOptionalValueReq allocation,
                          DonationFormContentReq formContent) {
        Id = id;
        Name = name;
        Text = text;
        Allocation = allocation;
        FormContent = formContent;
    }

    public Guid Id { get; }
    public string Name { get; }
    public string Text { get; }
    public AllocationIntentWithOptionalValueReq Allocation { get; }
    public DonationFormContentReq FormContent { get; }
}
