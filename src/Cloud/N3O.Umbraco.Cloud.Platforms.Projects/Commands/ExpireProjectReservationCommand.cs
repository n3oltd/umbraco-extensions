using N3O.Umbraco.Cloud.Platforms.Projects.NamedParameters;
using N3O.Umbraco.Mediator;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Commands;

public class ExpireProjectReservationCommand : Request<None, None> {
    public ExpireProjectReservationCommand(ProjectClaimsId projectClaimsId) {
        ProjectClaimsId = projectClaimsId;
    }

    public ProjectClaimsId ProjectClaimsId { get; }
}
