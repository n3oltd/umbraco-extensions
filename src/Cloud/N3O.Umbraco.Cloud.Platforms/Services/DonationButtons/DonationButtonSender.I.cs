using N3O.Umbraco.Cloud.Platforms.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IDonationButtonSender {
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task SendAsync(DonationButton donationButton, CancellationToken cancellationToken = default);
}
