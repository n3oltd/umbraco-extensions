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

public abstract class ProjectSearchIndexer<TDocument> : SearchIndexer<IPublishedContent, TDocument>
    where TDocument : ProjectDocument, new() {
    private readonly IMediaUrl _mediaUrl;
    private readonly IProjectRecords _projectRecords;

    protected ProjectSearchIndexer(ITypesenseClient typesenseClient,
                                   ISearchDocumentBuilder<TDocument> searchDocumentBuilder,
                                   IVariationContextAccessor variationContextAccessor,
                                   IMediaUrl mediaUrl,
                                   IProjectRecords projectRecords)
        : base(typesenseClient, searchDocumentBuilder, variationContextAccessor) {
        _mediaUrl = mediaUrl;
        _projectRecords = projectRecords;
    }

    protected override async Task ProcessContentAsync(ISearchDocumentBuilder<TDocument> builder,
                                                      IPublishedContent content) {
        var project = content.As<ProjectContent>();
        var projectRecord = await _projectRecords.GetAsync(project);
        var collectionIds = project.Collection.Select(x => x.Key.ToString()).ToList();
        var thumbnailUrl = project.Image.IfNotNull(x => _mediaUrl.GetMediaUrl(x));

        builder.Set(projectDocument => projectDocument.Code = project.Code);
        builder.Set(projectDocument => projectDocument.CollectionIds = collectionIds);
        builder.Set(projectDocument => projectDocument.CreatedAt = content.CreateDate.ToInstant());
        builder.Set(projectDocument => projectDocument.FundDimension1 = projectRecord.FundDimensions.Dimension1);
        builder.Set(projectDocument => projectDocument.FundDimension2 = projectRecord.FundDimensions.Dimension2);
        builder.Set(projectDocument => projectDocument.FundDimension3 = projectRecord.FundDimensions.Dimension3);
        builder.Set(projectDocument => projectDocument.FundDimension4 = projectRecord.FundDimensions.Dimension4);
        builder.Set(projectDocument => projectDocument.Name = projectRecord.Name);
        builder.Set(projectDocument => projectDocument.PageUrl = content.AbsoluteUrl());
        builder.Set(projectDocument => projectDocument.SortOrder = content.SortOrder);
        builder.Set(projectDocument => projectDocument.Summary = project.Summary.TrimOrNull());
        builder.Set(projectDocument => projectDocument.ThumbnailUrl = thumbnailUrl);
        builder.Set(projectDocument => projectDocument.Title = project.Title.TrimOrNull());
    }

    protected override async Task<bool> ShouldIndexAsync(IPublishedContent content) {
        var project = content.As<ProjectContent>();

        return !project.HidePage && await _projectRecords.IsPublishedAsync(project);
    }
}

public class ProjectSearchIndexer : ProjectSearchIndexer<ProjectDocument> {
    public ProjectSearchIndexer(ITypesenseClient typesenseClient,
                                ISearchDocumentBuilder<ProjectDocument> searchDocumentBuilder,
                                IVariationContextAccessor variationContextAccessor,
                                IMediaUrl mediaUrl,
                                IProjectRecords projectRecords)
        : base(typesenseClient, searchDocumentBuilder, variationContextAccessor, mediaUrl, projectRecords) { }
}
