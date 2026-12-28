using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Platforms.Lookups;

public class ElementLinkCategory : Lookup {
    public ElementLinkCategory(string id) : base(id) { }
}

public class ElementLinkCategories : StaticLookupsCollection<ElementLinkCategory> {
    public static readonly ElementLinkCategory Cart = new("cart");
    public static readonly ElementLinkCategory DonationButton = new("donationButton");
    public static readonly ElementLinkCategory DonationForm = new("donationForm");
    public static readonly ElementLinkCategory MyAccount = new("myAccount");
    public static readonly ElementLinkCategory ZakatCalculator = new("zakatCalculator");
}
