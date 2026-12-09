using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Models;

namespace N3O.Umbraco.Cloud.Lookups;

public class AccountTag : Tag {
    public AccountTag(string id, string name) : base(id, name) { }
}

[Order(int.MaxValue)]
public class AccountTags : Tags<AccountTag> {
    public AccountTags(ICdnClient cdnClient) : base(cdnClient) { }

    protected override AccountTag CreateTag(PublishedTagDefinition publishedTagDefinition) {
        return new AccountTag(publishedTagDefinition.Id, publishedTagDefinition.Name);
    }

    protected override TaggableKind TaggableKind => TaggableKinds.Account;
}