using N3O.Umbraco.Mediator;
using N3O.Umbraco.Scheduler.Models;

namespace N3O.Umbraco.Scheduler.Commands;

public class PropagateDependencyChangeCommand : Request<DependencyChangeReq, None> { }
