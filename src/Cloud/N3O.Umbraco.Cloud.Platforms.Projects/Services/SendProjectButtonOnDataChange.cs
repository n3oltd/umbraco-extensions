using N3O.Umbraco.Cloud.Platforms.Projects.Commands;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Parameters;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class SendProjectButtonOnDataChange : IContentDataChangedHandler {
    private static readonly string ProjectAlias = AliasHelper<ProjectContent>.ContentTypeAlias();

    private readonly IBackgroundJob _backgroundJob;

    public SendProjectButtonOnDataChange(IBackgroundJob backgroundJob) {
        _backgroundJob = backgroundJob;
    }

    public Task HandleAsync(IPublishedContent content, CancellationToken cancellationToken = default) {
        if (content.ContentType.Alias.EqualsInvariant(ProjectAlias)) {
            _backgroundJob.EnqueueCommand<SendProjectButtonCommand>(m => m.Add<ContentId>(content.Key.ToString()),
                                                                    content.Key);
        }

        return Task.CompletedTask;
    }
}
