using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Hosting;
using System;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Services;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Controllers;

public class ProjectInfoVisibilityController : WorkspaceVisibilityController {
    private static readonly string ProjectAlias = AliasHelper<ProjectContent>.ContentTypeAlias();

    private readonly IContentService _contentService;
    private readonly ProjectsOptions _options;

    public ProjectInfoVisibilityController(IContentService contentService, IOptions<ProjectsOptions> options) {
        _contentService = contentService;
        _options = options.Value;
    }

    protected override Task<bool> IsVisibleAsync(Guid contentId) {
        var content = _contentService.GetById(contentId);

        return Task.FromResult(content != null &&
                               _options.ManageProjects &&
                               content.ContentType.Alias.EqualsInvariant(ProjectAlias));
    }
}
