using N3O.Umbraco.Attributes;
using N3O.Umbraco.Dependencies;
using System.Collections.Generic;

namespace N3O.Umbraco.Scheduler.Models;

public class DependencyChangeReq {
    [Name("Path")]
    public IEnumerable<DependencyReference> Path { get; set; }

    [Name("Reference")]
    public DependencyReference Reference { get; set; }

    [Name("Reference Handled")]
    public bool? ReferenceHandled { get; set; }
}
