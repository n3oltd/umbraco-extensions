using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Platforms.Lookups;

public class DonationFormParameterDataSource : LookupsDataSource<DonationFormParameter> {
    public DonationFormParameterDataSource(ILookups lookups) : base(lookups) { }

    public override string Name => "Donation Form Parameters";
    public override string Description => "Data source for donation form parameters";
    public override string Icon => "icon-lock";

    protected override string GetIcon(DonationFormParameter donationFormParameter) => "icon-lock";
}
