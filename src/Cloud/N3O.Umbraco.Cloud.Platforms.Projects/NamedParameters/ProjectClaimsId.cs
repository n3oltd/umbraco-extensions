using N3O.Umbraco.Entities;
using N3O.Umbraco.Parameters;

namespace N3O.Umbraco.Cloud.Platforms.Projects.NamedParameters;

public class ProjectClaimsId : NamedParameter<EntityId> {
    public override string Name => "projectClaimsId";
}
