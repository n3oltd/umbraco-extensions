using N3O.Umbraco.Dependencies;
using N3O.Umbraco.Scheduler.Commands;
using N3O.Umbraco.Scheduler.Extensions;
using N3O.Umbraco.Scheduler.Models;

namespace N3O.Umbraco.Scheduler;

public class DependencyChanges : IDependencyChanges {
    private readonly IBackgroundJob _backgroundJob;

    public DependencyChanges(IBackgroundJob backgroundJob) {
        _backgroundJob = backgroundJob;
    }

    public void Raise(DependencyReference reference, bool referenceHandled = false) {
        var req = new DependencyChangeReq();
        req.Path = [];
        req.Reference = reference;
        req.ReferenceHandled = referenceHandled;

        _backgroundJob.EnqueueCommand<PropagateDependencyChangeCommand, DependencyChangeReq>(req,
                                                                                            reference.Kind,
                                                                                            reference.Id);
    }
}
