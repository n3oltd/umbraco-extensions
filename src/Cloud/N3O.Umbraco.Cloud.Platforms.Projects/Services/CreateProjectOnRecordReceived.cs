using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Extensions;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Data;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Extensions;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class CreateProjectOnRecordReceived : IExternalRecordReceivedHandler {
    private static readonly string CodeAlias = AliasHelper<ProjectContent>.PropertyAlias(x => x.Code);
    private static readonly string ProjectsAlias = AliasHelper<ProjectsContent>.ContentTypeAlias();

    private readonly IContentHelper _contentHelper;
    private readonly IContentService _contentService;
    private readonly ILanguageService _languageService;
    private readonly ProjectsOptions _options;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public CreateProjectOnRecordReceived(IContentHelper contentHelper,
                                         IContentService contentService,
                                         ILanguageService languageService,
                                         IOptions<ProjectsOptions> options,
                                         IWebHostEnvironment webHostEnvironment) {
        _contentHelper = contentHelper;
        _contentService = contentService;
        _languageService = languageService;
        _options = options.Value;
        _webHostEnvironment = webHostEnvironment;
    }

    public async Task HandleAsync(ExternalRecord externalRecord, CancellationToken cancellationToken = default) {
        if (ShouldCreate(externalRecord)) {
            await CreateAsync(externalRecord);
        }
    }

    private async Task CreateAsync(ExternalRecord externalRecord) {
        var container = GetContainer();
        var name = externalRecord.ToProjectRecord().Name;
        var project = _contentService.Create<ProjectContent>(name, container.Id);

        project.Key = externalRecord.Id;

        if (project.ContentType.VariesByCulture()) {
            var defaultCulture = await _languageService.GetDefaultIsoCodeAsync();

            project.SetCultureName(name, defaultCulture);
        }

        project.SetValue(CodeAlias, externalRecord.Key);

        var result = _contentService.Save(project);

        if (!result.Success) {
            throw new Exception($"Saving a page for project {externalRecord.Key.Quote()} did not succeed: {result.Result}");
        }
    }

    private IContent GetContainer() {
        var containers = _contentHelper.GetAllOfType(ProjectsAlias).Where(x => !x.Trashed).ToList();

        if (!containers.IsSingle()) {
            throw new Exception($"Expected a single {ProjectsAlias.Quote()} container but found {containers.Count}");
        }

        return containers.Single();
    }

    private bool ShouldCreate(ExternalRecord externalRecord) {
        return externalRecord.Source == _options.Source &&
               externalRecord.IsPublished &&
               _webHostEnvironment.IsStaging() &&
               _contentService.GetById(externalRecord.Id) == null;
    }
}
