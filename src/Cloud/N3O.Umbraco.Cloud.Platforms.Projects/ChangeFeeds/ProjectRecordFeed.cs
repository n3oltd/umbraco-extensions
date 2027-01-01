using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Projects.Commands;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Data.NamedParameters;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Projects.ChangeFeeds;

public class ProjectRecordFeed : ChangeFeed<ExternalRecord> {
    private readonly IBackgroundJob _backgroundJob;
    private readonly ProjectsOptions _options;

    public ProjectRecordFeed(ILogger<ProjectRecordFeed> logger,
                             IBackgroundJob backgroundJob,
                             IOptions<ProjectsOptions> options)
        : base(logger) {
        _backgroundJob = backgroundJob;
        _options = options.Value;
    }

    protected override Task ProcessChangeAsync(EntityChange<ExternalRecord> entityChange) {
        var externalRecord = entityChange.SessionEntity;

        if (_options.ManageProjects) {
            ProjectsOptions.EnsureConfigured(nameof(ProjectsOptions.Source), _options.Source);

            if (externalRecord != null && externalRecord.Source == _options.Source) {
                _backgroundJob.EnqueueCommand<CreateProjectCommand>(m => m.Add<ExternalRecordId>(externalRecord.Id),
                                                                    externalRecord.Key);
            }
        }

        return Task.CompletedTask;
    }
}
