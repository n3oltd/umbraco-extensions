using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Lookups;

public class AccountLabelDataSource : TagDataSource<AccountTag> {
    public AccountLabelDataSource(ILookups lookups) : base(lookups) { }

    protected override TaggableKind TaggableKind => TaggableKinds.Account;
}