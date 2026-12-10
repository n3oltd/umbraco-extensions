using N3O.Umbraco.Content;
using N3O.Umbraco.Dependencies;
using N3O.Umbraco.Parameters;
using N3O.Umbraco.Scheduler;
using N3O.Umbraco.Scheduler.Extensions;
using N3O.Umbraco.Search.Typesense.Commands;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Search.Typesense.Dependencies;

public class ReindexDependentContent : IDependentHandler {
    private readonly IBackgroundJob _backgroundJob;
    private readonly IContentLocator _contentLocator;
    private readonly IEnumerable<ISearchIndexer> _searchIndexers;

    public ReindexDependentContent(IBackgroundJob backgroundJob,
                                   IContentLocator contentLocator,
                                   IEnumerable<ISearchIndexer> searchIndexers) {
        _backgroundJob = backgroundJob;
        _contentLocator = contentLocator;
        _searchIndexers = searchIndexers;
    }

    public bool CanHandle(DependencyReference reference) {
        return reference.Kind == ContentDependencyKinds.Document;
    }

    public Task HandleAsync(DependencyReference reference, CancellationToken cancellationToken) {
        var content = _contentLocator.ById(Guid.Parse(reference.Id));

        if (content != null && _searchIndexers.Any(x => x.CanIndex(content.ContentType.Alias))) {
            _backgroundJob.EnqueueCommand<IndexContentCommand>(m => m.Add<ContentId>(content.Key.ToString()),
                                                               content.Key);
        }

        return Task.CompletedTask;
    }
}
