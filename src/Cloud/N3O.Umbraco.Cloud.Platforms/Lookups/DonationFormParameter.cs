using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Platforms.Lookups;

public class DonationFormParameter : NamedLookup {
    public DonationFormParameter(string id, string name) : base(id, name) { }
}

public class DonationFormParameters : StaticLookupsCollection<DonationFormParameter> {
    public static readonly DonationFormParameter Amount = new("amount", "Amount");
    public static readonly DonationFormParameter FundDimension1 = new("fundDimension1", "Fund Dimension 1");
    public static readonly DonationFormParameter FundDimension2 = new("fundDimension2", "Fund Dimension 2");
    public static readonly DonationFormParameter FundDimension3 = new("fundDimension3", "Fund Dimension 3");
    public static readonly DonationFormParameter FundDimension4 = new("fundDimension4", "Fund Dimension 4");
    public static readonly DonationFormParameter GiftType = new("giftType", "Gift Type");
}
