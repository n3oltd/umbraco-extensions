using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using N3O.Umbraco.Cloud.Platforms.Projects.Commands;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Extensions;
using N3O.Umbraco.Content;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Mediator;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Handlers;

public class CreateProjectHandler : IRequestHandler<CreateProjectCommand, None, None> {
    private static readonly string CodeAlias = AliasHelper<ProjectContent>.PropertyAlias(x => x.Code);
    private static readonly string ProjectAlias = AliasHelper<ProjectContent>.ContentTypeAlias();
    private static readonly string ProjectsAlias = AliasHelper<ProjectsContent>.ContentTypeAlias();

    private readonly IContentHelper _contentHelper;
    private readonly IContentService _contentService;
    private readonly ILanguageService _languageService;
    private readonly IRepository<ExternalRecord> _repository;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public CreateProjectHandler(IContentHelper contentHelper,
                                IContentService contentService,
                                ILanguageService languageService,
                                IRepository<ExternalRecord> repository,
                                IWebHostEnvironment webHostEnvironment) {
        _contentHelper = contentHelper;
        _contentService = contentService;
        _languageService = languageService;
        _repository = repository;
        _webHostEnvironment = webHostEnvironment;
    }

    public async Task<None> Handle(CreateProjectCommand req, CancellationToken cancellationToken) {
        var externalRecord = await req.ExternalRecordId.RunAsync(_repository.GetAsync, true, cancellationToken);

        if (ShouldCreate(externalRecord)) {
            await CreateAsync(externalRecord);
        }

        return None.Empty;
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
            throw new Exception($"Saving project {externalRecord.Key.Quote()} did not succeed: {result.Result}");
        }
    }

    private IContent GetContainer() {
        var containers = _contentHelper.GetAllOfType(ProjectsAlias).Where(x => !x.Trashed).ToList();

        if (!containers.IsSingle()) {
            throw new Exception($"Expected a single {ProjectsAlias.Quote()} container but found {containers.Count}");
        }

        return containers.Single();
    }

    private bool HasPage(ExternalRecord externalRecord) {
        return _contentHelper.GetAllOfType(ProjectAlias)
                             .Any(x => x.Key == (Guid) externalRecord.Id ||
                                       x.GetValue<string>(CodeAlias) == externalRecord.Key);
    }

    private bool ShouldCreate(ExternalRecord externalRecord) {
        return externalRecord.IsPublished &&
               _webHostEnvironment.IsStaging() &&
               !HasPage(externalRecord);
    }
}
