using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using NodaTime;
using System;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class DonationButton : Value {
    public DonationButton(Guid id,
                          string name,
                          string text,
                          AllocationIntentWithOptionalValueReq allocation,
                          DonationFormContentReq formContent,
                          Campaign campaign,
                          Duration? reserveFor) {
        Id = id;
        Name = name;
        Text = text;
        Allocation = allocation;
        FormContent = formContent;
        Campaign = campaign;
        ReserveFor = reserveFor;
    }

    public Guid Id { get; }
    public string Name { get; }
    public string Text { get; }
    public AllocationIntentWithOptionalValueReq Allocation { get; }
    public DonationFormContentReq FormContent { get; }
    public Campaign Campaign { get; }
    public Duration? ReserveFor { get; }
}
