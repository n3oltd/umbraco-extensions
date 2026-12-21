using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Extensions;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class ProjectRecords : IProjectRecords {
    private readonly ProjectsOptions _options;
    private readonly IRepository<ExternalRecord> _repository;

    public ProjectRecords(IOptions<ProjectsOptions> options, IRepository<ExternalRecord> repository) {
        _options = options.Value;
        _repository = repository;
    }

    public async Task<ProjectRecord> GetAsync(ProjectContent project, CancellationToken cancellationToken = default) {
        var id = ExternalRecord.GetId(_options.Source, project.Code);
        var externalRecord = await _repository.GetAsync(id, cancellationToken);

        return externalRecord?.ToProjectRecord();
    }
}
