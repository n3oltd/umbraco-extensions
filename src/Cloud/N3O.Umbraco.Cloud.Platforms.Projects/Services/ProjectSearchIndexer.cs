using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Search.Typesense;
using NodaTime.Extensions;
using System.Threading.Tasks;
using Typesense;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class ProjectSearchIndexer : SearchIndexer<IPublishedContent, ProjectDocument>, ISearchIndexer {
    private static readonly string ProjectAlias = AliasHelper<ProjectContent>.ContentTypeAlias();

    private readonly IProjectRecords _projectRecords;
    private ProjectRecord _projectRecord;

    public ProjectSearchIndexer(ITypesenseClient typesenseClient,
                                ISearchDocumentBuilder<ProjectDocument> searchDocumentBuilder,
                                IVariationContextAccessor variationContextAccessor,
                                IProjectRecords projectRecords)
        : base(typesenseClient, searchDocumentBuilder, variationContextAccessor) {
        _projectRecords = projectRecords;
    }

    bool ISearchIndexer.CanIndex(IPublishedContent content) {
        return content.ContentType.Alias.EqualsInvariant(ProjectAlias);
    }

    async Task ISearchIndexer.IndexAsync(IPublishedContent content, string culture) {
        _projectRecord = await _projectRecords.GetAsync(content.As<ProjectContent>());

        if (_projectRecord?.IsPublished == true) {
            await base.IndexAsync(content, culture);
        } else {
            await DeleteAsync(content.Key);
        }
    }

    protected override Task ProcessContentAsync(ISearchDocumentBuilder<ProjectDocument> builder,
                                                IPublishedContent content) {
        var project = content.As<ProjectContent>();
        var fundDimensions = _projectRecord.FundDimensions;

        builder.Set(projectDocument => projectDocument.Code = project.Code);
        builder.Set(projectDocument => projectDocument.CreatedAt = content.CreateDate.ToInstant());
        builder.Set(projectDocument => projectDocument.Locations = fundDimensions.Dimension1);
        builder.Set(projectDocument => projectDocument.Name = _projectRecord.Name);
        builder.Set(projectDocument => projectDocument.PageUrl = content.AbsoluteUrl());
        builder.Set(projectDocument => projectDocument.SortOrder = content.SortOrder);
        builder.Set(projectDocument => projectDocument.Stipulations = fundDimensions.Dimension3);
        builder.Set(projectDocument => projectDocument.Themes = fundDimensions.Dimension2);

        return Task.CompletedTask;
    }
}
