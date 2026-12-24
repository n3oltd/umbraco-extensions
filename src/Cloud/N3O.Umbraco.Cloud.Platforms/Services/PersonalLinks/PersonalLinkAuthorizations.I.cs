using N3O.Umbraco.Entities;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IPersonalLinkAuthorizations {
    string Get(EntityId recordId);
    void Keep(EntityId recordId, string accountAuthorization);
}
