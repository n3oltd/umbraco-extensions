using N3O.Umbraco.Cloud.Platforms.Models;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class ProjectDonationButtonResult {
    private ProjectDonationButtonResult(DonationButton donationButton, string unavailableReason) {
        DonationButton = donationButton;
        UnavailableReason = unavailableReason;
    }

    public DonationButton DonationButton { get; }
    public string UnavailableReason { get; }

    public static ProjectDonationButtonResult ForAvailable(DonationButton donationButton) {
        return new ProjectDonationButtonResult(donationButton, null);
    }

    public static ProjectDonationButtonResult ForUnavailable(string reason) {
        return new ProjectDonationButtonResult(null, reason);
    }
}
