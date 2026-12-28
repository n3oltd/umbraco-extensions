using N3O.Umbraco.Mediator;
using N3O.Umbraco.Parameters;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Commands;

public class SendProjectButtonCommand : Request<None, None> {
    public SendProjectButtonCommand(ContentId contentId) {
        ContentId = contentId;
    }

    public ContentId ContentId { get; }
}
