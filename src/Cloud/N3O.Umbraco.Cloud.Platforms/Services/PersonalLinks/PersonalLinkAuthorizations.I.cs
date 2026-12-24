using N3O.Umbraco.Entities;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IPersonalLinkAuthorizations {
    void Forget(EntityId id);
    string Get(EntityId id);
    void Keep(EntityId id, string accountAuthorization);
}
