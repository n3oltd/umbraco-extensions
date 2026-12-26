using N3O.Umbraco.Cloud.Platforms.Models;
using System;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IDonationButtonSender {
    void Deactivate(Guid id);
    void Send(DonationButton donationButton);
}
