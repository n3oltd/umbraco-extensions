using N3O.Umbraco.Cloud.Platforms.Clients;

namespace N3O.Umbraco.Cloud.Platforms.Content;

public interface IHoldDonationFormStateContent {
    DonationFormStateContent FormState { get; }

    void PopulateOptions(DonationFormOptionsReq options);
}