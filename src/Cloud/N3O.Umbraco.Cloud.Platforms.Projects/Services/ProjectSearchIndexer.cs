using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Media;
using N3O.Umbraco.Search.Typesense;
using NodaTime.Extensions;
using System.Linq;
using System.Threading.Tasks;
using Typesense;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class ProjectSearchIndexer : SearchIndexer<IPublishedContent, ProjectDocument>, ISearchIndexer {
    private readonly IMediaUrl _mediaUrl;
    private readonly IProjectRecords _projectRecords;
    private ProjectRecord _projectRecord;

    public ProjectSearchIndexer(ITypesenseClient typesenseClient,
                                ISearchDocumentBuilder<ProjectDocument> searchDocumentBuilder,
                                IVariationContextAccessor variationContextAccessor,
                                IMediaUrl mediaUrl,
                                IProjectRecords projectRecords)
        : base(typesenseClient, searchDocumentBuilder, variationContextAccessor) {
        _mediaUrl = mediaUrl;
        _projectRecords = projectRecords;
    }

    bool ISearchIndexer.CanIndex(IPublishedContent content) {
        return CanIndex(content.ContentType.Alias);
    }

    async Task ISearchIndexer.IndexAsync(IPublishedContent content, string culture) {
        var variationContext = culture.HasValue() ? new VariationContext(culture) : null;

        _projectRecord = await _projectRecords.GetAsync(content.As<ProjectContent>(variationContext));

        if (_projectRecord?.IsPublished == true) {
            await base.IndexAsync(content, culture);
        } else if (!culture.HasValue()) {
            await DeleteAsync(content.Key);
        }
    }

    protected override Task ProcessContentAsync(ISearchDocumentBuilder<ProjectDocument> builder,
                                                IPublishedContent content) {
        var project = content.As<ProjectContent>();
        var collectionIds = project.Collection.Select(x => x.Key.ToString()).ToList();
        var fundDimensions = _projectRecord.FundDimensions;

        builder.Set(projectDocument => projectDocument.Code = project.Code);
        builder.Set(projectDocument => projectDocument.CollectionIds = collectionIds);
        builder.Set(projectDocument => projectDocument.CreatedAt = content.CreateDate.ToInstant());
        builder.Set(projectDocument => projectDocument.Dimension1 = fundDimensions.Dimension1);
        builder.Set(projectDocument => projectDocument.Dimension2 = fundDimensions.Dimension2);
        builder.Set(projectDocument => projectDocument.Dimension3 = fundDimensions.Dimension3);
        builder.Set(projectDocument => projectDocument.Dimension4 = fundDimensions.Dimension4);
        builder.Set(projectDocument => projectDocument.Name = _projectRecord.Name);
        builder.Set(projectDocument => projectDocument.PageUrl = content.AbsoluteUrl());
        builder.Set(projectDocument => projectDocument.SortOrder = content.SortOrder);
        builder.Set(projectDocument => projectDocument.Summary = project.Summary.TrimOrNull());
        builder.Set(projectDocument => projectDocument.ThumbnailUrl = _mediaUrl.GetMediaUrl(project.Image));
        builder.Set(projectDocument => projectDocument.Title = project.Title.TrimOrNull());

        return Task.CompletedTask;
    }
}
