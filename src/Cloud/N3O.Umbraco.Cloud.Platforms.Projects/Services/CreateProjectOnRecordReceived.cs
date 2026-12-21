using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Projects.Commands;
using N3O.Umbraco.Cloud.Platforms.Projects.NamedParameters;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Data;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class CreateProjectOnRecordReceived : IExternalRecordReceivedHandler {
    private readonly IBackgroundJob _backgroundJob;
    private readonly ProjectsOptions _options;

    public CreateProjectOnRecordReceived(IBackgroundJob backgroundJob, IOptions<ProjectsOptions> options) {
        _backgroundJob = backgroundJob;
        _options = options.Value;
    }

    public Task HandleAsync(ExternalRecord externalRecord, CancellationToken cancellationToken = default) {
        if (externalRecord.Source == _options.Source) {
            _backgroundJob.EnqueueCommand<CreateProjectCommand>(m => m.Add<ExternalRecordId>(externalRecord.Id),
                                                                externalRecord.Key);
        }

        return Task.CompletedTask;
    }
}
