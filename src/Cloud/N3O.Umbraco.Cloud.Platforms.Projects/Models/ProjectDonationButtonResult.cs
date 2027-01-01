using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Lookups;
using N3O.Umbraco.Giving.Allocations.Lookups;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class ProjectDonationButtonResult {
    private ProjectDonationButtonResult(AvailabilityStatus availabilityStatus,
                                        DonationButton donationButton,
                                        int? placesLeft,
                                        PriceSource priceSource,
                                        FeedbackScheme scheme,
                                        string unavailableReason) {
        AvailabilityStatus = availabilityStatus;
        DonationButton = donationButton;
        PlacesLeft = placesLeft;
        PriceSource = priceSource;
        Scheme = scheme;
        UnavailableReason = unavailableReason;
    }

    public AvailabilityStatus AvailabilityStatus { get; }
    public DonationButton DonationButton { get; }
    public int? PlacesLeft { get; }
    public PriceSource PriceSource { get; }
    public FeedbackScheme Scheme { get; }
    public string UnavailableReason { get; }

    public static ProjectDonationButtonResult ForAvailable(DonationButton donationButton,
                                                           AvailabilityStatus availabilityStatus,
                                                           int? placesLeft,
                                                           FeedbackScheme scheme,
                                                           PriceSource priceSource) {
        return new ProjectDonationButtonResult(availabilityStatus,
                                               donationButton,
                                               placesLeft,
                                               priceSource,
                                               scheme,
                                               null);
    }

    public static ProjectDonationButtonResult ForUnavailable(string reason,
                                                             AvailabilityStatus availabilityStatus,
                                                             int? placesLeft) {
        return new ProjectDonationButtonResult(availabilityStatus, null, placesLeft, null, null, reason);
    }
}
