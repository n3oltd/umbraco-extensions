using N3O.Umbraco.Cloud.Platforms.Projects.NamedParameters;
using N3O.Umbraco.Mediator;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Commands;

public class CreateProjectCommand : Request<None, None> {
    public CreateProjectCommand(ExternalRecordId externalRecordId) {
        ExternalRecordId = externalRecordId;
    }

    public ExternalRecordId ExternalRecordId { get; }
}
