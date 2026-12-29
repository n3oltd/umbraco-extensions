using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Lookups;

public class AvailabilityStatus : NamedLookup {
    public AvailabilityStatus(string id, string name, string unavailableReason) : base(id, name) {
        UnavailableReason = unavailableReason;
    }

    public string UnavailableReason { get; }
}

public class AvailabilityStatuses : StaticLookupsCollection<AvailabilityStatus> {
    public static readonly AvailabilityStatus Available = new("available", "Available", null);

    public static readonly AvailabilityStatus BeingFunded = new("beingFunded",
                                                                "Being funded",
                                                                "every place left is reserved in a basket");

    public static readonly AvailabilityStatus Funded = new("funded", "Funded", "it has no capacity left");
}
