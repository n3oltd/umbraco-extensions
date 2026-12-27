using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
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

        return externalRecord.IfNotNull(ToProjectRecord);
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

    private ProjectRecord ToProjectRecord(ExternalRecord externalRecord) {
        var data = externalRecord.Data;
        var name = data.Value<string>("name");
        var location = data.Value<string>("location");
        var theme = data.Value<string>("theme");
        var stipulations = data["stipulations"]?.ToObject<IEnumerable<string>>();
        var fundDimensions = data["fundDimensions"]?.ToObject<ProjectRecordFundDimensions>() ??
                             new ProjectRecordFundDimensions(null, null, null, null);
        var schemes = data["schemes"]?.ToObject<IEnumerable<ProjectRecordScheme>>();

        return new ProjectRecord(name,
                                 externalRecord.IsPublished,
                                 location,
                                 theme,
                                 stipulations,
                                 fundDimensions,
                                 schemes);
    }
}
