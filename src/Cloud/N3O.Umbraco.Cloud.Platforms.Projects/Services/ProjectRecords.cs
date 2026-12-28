using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Extensions;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using System;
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
        var externalRecord = await GetExternalRecordAsync(project, cancellationToken);

        return externalRecord.IfNotNull(x => x.ToProjectRecord());
    }

    public async Task<bool> IsPublishedAsync(ProjectContent project, CancellationToken cancellationToken = default) {
        var externalRecord = await GetExternalRecordAsync(project, cancellationToken);

        return externalRecord?.IsPublished == true;
    }

    private async Task<ExternalRecord> GetExternalRecordAsync(ProjectContent project,
                                                              CancellationToken cancellationToken) {
        if (!_options.Source.HasValue()) {
            throw new Exception($"{ProjectsOptions.SectionName}:{nameof(ProjectsOptions.Source)} is not configured");
        }

        var id = ExternalRecord.GetId(_options.Source, project.Code);

        return await _repository.GetAsync(id, cancellationToken);
    }
}
