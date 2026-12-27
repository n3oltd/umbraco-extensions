using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Content;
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

public class ProjectSearchIndexer : SearchIndexer<IPublishedContent, ProjectDocument> {
    private const string ClassificationAlias = "classification";
    private const string EndAlias = "end";
    private const string PeopleHelpedAlias = "peopleHelped";
    private const string ProvinceAlias = "province";
    private const string StartAlias = "start";

    private readonly IContentVisibility _contentVisibility;
    private readonly IExternalValues _externalValues;
    private readonly IMediaUrl _mediaUrl;
    private readonly IProjectRecords _projectRecords;

    public ProjectSearchIndexer(ITypesenseClient typesenseClient,
                                ISearchDocumentBuilder<ProjectDocument> searchDocumentBuilder,
                                IVariationContextAccessor variationContextAccessor,
                                IContentVisibility contentVisibility,
                                IExternalValues externalValues,
                                IMediaUrl mediaUrl,
                                IProjectRecords projectRecords)
        : base(typesenseClient, searchDocumentBuilder, variationContextAccessor) {
        _contentVisibility = contentVisibility;
        _externalValues = externalValues;
        _mediaUrl = mediaUrl;
        _projectRecords = projectRecords;
    }

    protected override async Task ProcessContentAsync(ISearchDocumentBuilder<ProjectDocument> builder,
                                                      IPublishedContent content) {
        var project = content.As<ProjectContent>();
        var projectRecord = await _projectRecords.GetAsync(project);
        var beneficiaryGroups = project.BeneficiaryGroups.OrEmpty().Select(x => x.Name).ToList();
        var classification = await GetExternalValueAsync<string>(content, ClassificationAlias);
        var collectionIds = project.Collection.Select(x => x.Key.ToString()).ToList();
        var end = await GetExternalValueAsync<LocalDate?>(content, EndAlias);
        var peopleHelped = await GetExternalValueAsync<decimal?>(content, PeopleHelpedAlias);
        var province = await GetExternalValueAsync<string>(content, ProvinceAlias);
        var start = await GetExternalValueAsync<LocalDate?>(content, StartAlias);
        var thumbnailUrl = project.Image.IfNotNull(x => _mediaUrl.GetMediaUrl(x));

        builder.Set(projectDocument => projectDocument.BeneficiaryGroups = beneficiaryGroups);
        builder.Set(projectDocument => projectDocument.Code = project.Code);
        builder.Set(projectDocument => projectDocument.CollectionIds = collectionIds);
        builder.Set(projectDocument => projectDocument.Country = projectRecord.Location.TrimOrNull());
        builder.Set(projectDocument => projectDocument.CreatedAt = content.CreateDate.ToInstant());
        builder.Set(projectDocument => projectDocument.DeliveryWeeks = GetDeliveryWeeks(start, end));
        builder.Set(projectDocument => projectDocument.End = end);
        builder.Set(projectDocument => projectDocument.Name = projectRecord.Name);
        builder.Set(projectDocument => projectDocument.PageUrl = content.AbsoluteUrl());
        builder.Set(projectDocument => projectDocument.PeopleHelped = (int?) peopleHelped);
        builder.Set(projectDocument => projectDocument.ProjectType = classification.TrimOrNull());
        builder.Set(projectDocument => projectDocument.Region = province.TrimOrNull());
        builder.Set(projectDocument => projectDocument.SortOrder = content.SortOrder);
        builder.Set(projectDocument => projectDocument.Start = start);
        builder.Set(projectDocument => projectDocument.Stipulations = projectRecord.Stipulations);
        builder.Set(projectDocument => projectDocument.Summary = project.Summary.TrimOrNull());
        builder.Set(projectDocument => projectDocument.Theme = projectRecord.Theme.TrimOrNull());
        builder.Set(projectDocument => projectDocument.ThumbnailUrl = thumbnailUrl);
        builder.Set(projectDocument => projectDocument.Title = project.Title.TrimOrNull());
    }

    protected override async Task<bool> ShouldIndexAsync(IPublishedContent content) {
        return _contentVisibility.IsVisible(content) &&
               await _projectRecords.IsPublishedAsync(content.As<ProjectContent>());
    }

    private int? GetDeliveryWeeks(LocalDate? start, LocalDate? end) {
        if (start == null || end == null || end <= start) {
            return null;
        } else {
            var days = Period.Between(start.Value, end.Value, PeriodUnits.Days).Days;

            return (int) Math.Ceiling(days / 7m);
        }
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
