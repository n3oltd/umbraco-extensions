using N3O.Umbraco.Content;
using N3O.Umbraco.Parameters;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using N3O.Umbraco.Search.Typesense.Commands;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Search.Typesense;

public class IndexContentOnDataChange : IContentDataChangedHandler {
    private readonly IBackgroundJob _backgroundJob;
    private readonly IEnumerable<ISearchIndexer> _searchIndexers;

    public IndexContentOnDataChange(IBackgroundJob backgroundJob, IEnumerable<ISearchIndexer> searchIndexers) {
        _backgroundJob = backgroundJob;
        _searchIndexers = searchIndexers;
    }

    public Task HandleAsync(IPublishedContent content, CancellationToken cancellationToken = default) {
        if (_searchIndexers.Any(x => x.CanIndex(content.ContentType.Alias))) {
            _backgroundJob.EnqueueCommand<IndexContentCommand>(m => m.Add<ContentId>(content.Key.ToString()),
                                                               content.Key);
        }

        return Task.CompletedTask;
    }
}
