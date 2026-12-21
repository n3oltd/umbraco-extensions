using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Data;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Media;
using N3O.Umbraco.Search.Typesense;
using NodaTime;
using NodaTime.Extensions;
using System;
using System.Linq;
using System.Threading.Tasks;
using Typesense;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class ProjectSearchIndexer : SearchIndexer<IPublishedContent, ProjectDocument>, ISearchIndexer {
    private const string ClassificationAlias = "classification";
    private const string EndAlias = "end";
    private const string PeopleHelpedAlias = "peopleHelped";
    private const string ProvinceAlias = "province";
    private const string StartAlias = "start";

    private readonly IExternalValues _externalValues;
    private readonly IMediaUrl _mediaUrl;
    private readonly IProjectRecords _projectRecords;
    private ProjectRecord _projectRecord;

    public ProjectSearchIndexer(ITypesenseClient typesenseClient,
                                ISearchDocumentBuilder<ProjectDocument> searchDocumentBuilder,
                                IVariationContextAccessor variationContextAccessor,
                                IExternalValues externalValues,
                                IMediaUrl mediaUrl,
                                IProjectRecords projectRecords)
        : base(typesenseClient, searchDocumentBuilder, variationContextAccessor) {
        _externalValues = externalValues;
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

    protected override async Task ProcessContentAsync(ISearchDocumentBuilder<ProjectDocument> builder,
                                                      IPublishedContent content) {
        var project = content.As<ProjectContent>();
        var classification = await GetExternalValueAsync<string>(content, ClassificationAlias);
        var collectionIds = project.Collection.Select(x => x.Key.ToString()).ToList();
        var end = await GetExternalValueAsync<LocalDate?>(content, EndAlias);
        var fundDimensions = _projectRecord.FundDimensions;
        var peopleHelped = await GetExternalValueAsync<decimal?>(content, PeopleHelpedAlias);
        var province = await GetExternalValueAsync<string>(content, ProvinceAlias);
        var start = await GetExternalValueAsync<LocalDate?>(content, StartAlias);
        var thumbnailUrl = project.Image.IfNotNull(x => _mediaUrl.GetMediaUrl(x));

        builder.Set(projectDocument => projectDocument.Classification = classification.TrimOrNull());
        builder.Set(projectDocument => projectDocument.Code = project.Code);
        builder.Set(projectDocument => projectDocument.CollectionIds = collectionIds);
        builder.Set(projectDocument => projectDocument.CreatedAt = content.CreateDate.ToInstant());
        builder.Set(projectDocument => projectDocument.DeliveryWeeks = GetDeliveryWeeks(start, end));
        builder.Set(projectDocument => projectDocument.Dimension1 = fundDimensions.Dimension1);
        builder.Set(projectDocument => projectDocument.Dimension2 = fundDimensions.Dimension2);
        builder.Set(projectDocument => projectDocument.Dimension3 = fundDimensions.Dimension3);
        builder.Set(projectDocument => projectDocument.Dimension4 = fundDimensions.Dimension4);
        builder.Set(projectDocument => projectDocument.End = end);
        builder.Set(projectDocument => projectDocument.Name = _projectRecord.Name);
        builder.Set(projectDocument => projectDocument.PageUrl = content.AbsoluteUrl());
        builder.Set(projectDocument => projectDocument.PeopleHelped = (int?) peopleHelped);
        builder.Set(projectDocument => projectDocument.Province = province.TrimOrNull());
        builder.Set(projectDocument => projectDocument.SortOrder = content.SortOrder);
        builder.Set(projectDocument => projectDocument.Start = start);
        builder.Set(projectDocument => projectDocument.Summary = project.Summary.TrimOrNull());
        builder.Set(projectDocument => projectDocument.ThumbnailUrl = thumbnailUrl);
        builder.Set(projectDocument => projectDocument.Title = project.Title.TrimOrNull());
    }

    private int? GetDeliveryWeeks(LocalDate? start, LocalDate? end) {
        if (start == null || end == null || end < start) {
            return null;
        }

        var days = Period.Between(start.Value, end.Value, PeriodUnits.Days).Days;

        return (int) Math.Ceiling(days / 7m);
    }

    private async Task<T> GetExternalValueAsync<T>(IPublishedContent content, string alias) {
        var editorAlias = content.ContentType.GetPropertyType(alias)?.EditorAlias;

        if (editorAlias.EqualsInvariant(DataConstants.PropertyEditorAliases.ExternalValue)) {
            return await _externalValues.GetAsync<T>(content, alias);
        } else {
            return default;
        }
    }
}
