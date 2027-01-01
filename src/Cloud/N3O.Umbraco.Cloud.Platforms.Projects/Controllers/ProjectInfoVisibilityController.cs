using N3O.Umbraco.Cloud.Platforms.Projects.Content;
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

    public ProjectInfoVisibilityController(IContentService contentService) {
        _contentService = contentService;
    }

    protected override Task<bool> IsVisibleAsync(Guid contentId) {
        var content = _contentService.GetById(contentId);

        return Task.FromResult(content != null && content.ContentType.Alias.EqualsInvariant(ProjectAlias));
    }
}
