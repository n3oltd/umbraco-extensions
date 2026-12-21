using N3O.Umbraco.Cloud.Platforms.Projects.Criteria;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Context;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Search.Typesense;
using N3O.Umbraco.Search.Typesense.Extensions;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Typesense;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class ProjectsFinder : IProjectsFinder {
    private const int PageSize = 250;

    private readonly ICultureAccessor _cultureAccessor;
    private readonly ISearcher<ProjectDocument> _searcher;

    public ProjectsFinder(ICultureAccessor cultureAccessor, ISearcher<ProjectDocument> searcher) {
        _cultureAccessor = cultureAccessor;
        _searcher = searcher;
    }

    public async Task<IReadOnlyList<ProjectDocument>> FindProjectsAsync(ProjectCriteria criteria = null,
                                                                        CancellationToken cancellationToken = default) {
        criteria ??= new ProjectCriteria();

        var culture = _cultureAccessor.GetCulture();
        var projectDocuments = new List<ProjectDocument>();
        SearchResult<ProjectDocument> searchResult;
        var page = 1;

        do {
            searchResult = await _searcher.SearchAsync(q => Apply(q, criteria, page), cancellationToken);

            projectDocuments.AddRange(searchResult.Hits.Select(x => x.Document));

            page++;
        } while (searchResult.Hits.Count == PageSize);

        return projectDocuments.Where(x => IsInvariantOrHasCulture(x, culture)).ToList();
    }

    private void Apply(ITypesenseSearchBuilder<ProjectDocument> q, ProjectCriteria criteria, int page) {
        q.Filter(c => c.ContainsAny(x => x.Dimension1, criteria.Dimension1)
                       .ContainsAny(x => x.Dimension2, criteria.Dimension2)
                       .ContainsAny(x => x.Dimension3, criteria.Dimension3)
                       .ContainsAny(x => x.Dimension4, criteria.Dimension4));
        q.OrderBy(x => x.SortOrder);
        q.Page(page, PageSize);
    }

    private bool IsInvariantOrHasCulture(ProjectDocument projectDocument, string culture) {
        return !projectDocument.Culture.HasValue() || projectDocument.Culture.EqualsInvariant(culture);
    }
}
