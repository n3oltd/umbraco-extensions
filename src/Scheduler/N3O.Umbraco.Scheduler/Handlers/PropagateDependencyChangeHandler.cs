using Microsoft.Extensions.Logging;
using N3O.Umbraco.Dependencies;
using N3O.Umbraco.Mediator;
using N3O.Umbraco.Scheduler.Commands;
using N3O.Umbraco.Scheduler.Extensions;
using N3O.Umbraco.Scheduler.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Scheduler.Handlers;

public class PropagateDependencyChangeHandler :
    IRequestHandler<PropagateDependencyChangeCommand, DependencyChangeReq, None> {
    private const int MaxDepth = 4;

    private readonly IBackgroundJob _backgroundJob;
    private readonly IReadOnlyList<IDependentFinder> _finders;
    private readonly IReadOnlyList<IDependentHandler> _handlers;
    private readonly ILogger<PropagateDependencyChangeHandler> _logger;

    public PropagateDependencyChangeHandler(IBackgroundJob backgroundJob,
                                            IEnumerable<IDependentFinder> finders,
                                            IEnumerable<IDependentHandler> handlers,
                                            ILogger<PropagateDependencyChangeHandler> logger) {
        _backgroundJob = backgroundJob;
        _finders = finders.ToList();
        _handlers = handlers.ToList();
        _logger = logger;
    }

    public async Task<None> Handle(PropagateDependencyChangeCommand req, CancellationToken cancellationToken) {
        var reference = req.Model.Reference;
        var path = req.Model.Path.Append(reference).ToList();

        if (req.Model.ReferenceHandled != true) {
            foreach (var handler in _handlers.Where(x => x.CanHandle(reference))) {
                await handler.HandleAsync(reference, cancellationToken);
            }
        }

        var dependents = await FindDependentsAsync(reference, path, cancellationToken);

        if (dependents.Any() && path.Count > MaxDepth) {
            _logger.LogWarning("Stopped propagating the change to {Kind} {Id} after {Depth} levels, " +
                               "leaving {Count} dependents",
                               reference.Kind,
                               reference.Id,
                               MaxDepth,
                               dependents.Count);

            return None.Empty;
        }

        foreach (var dependent in dependents) {
            Enqueue(dependent, path);
        }

        return None.Empty;
    }

    private void Enqueue(DependencyReference dependent, IEnumerable<DependencyReference> path) {
        var req = new DependencyChangeReq();
        req.Path = path;
        req.Reference = dependent;

        _backgroundJob.EnqueueCommand<PropagateDependencyChangeCommand, DependencyChangeReq>(req,
                                                                                            dependent.Kind,
                                                                                            dependent.Id);
    }

    private async Task<IReadOnlyList<DependencyReference>> FindDependentsAsync(DependencyReference reference,
                                                                                IEnumerable<DependencyReference> path,
                                                                                CancellationToken cancellationToken) {
        var dependents = new List<DependencyReference>();

        foreach (var finder in _finders.Where(x => x.CanFind(reference))) {
            var found = await finder.FindAsync(reference, cancellationToken);

            dependents.AddRange(found);
        }

        return dependents.Distinct().Except(path).ToList();
    }
}
