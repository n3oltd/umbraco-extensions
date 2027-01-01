using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class ProjectRecordScheme : Value {
    public ProjectRecordScheme(string id, int? capacity, Guid? projectSchemeId, IEnumerable<long> placed) {
        Id = id;
        Capacity = capacity;
        ProjectSchemeId = projectSchemeId;
        Placed = placed.OrEmpty().ToList();
    }

    public string Id { get; }
    public int? Capacity { get; }
    public Guid? ProjectSchemeId { get; }
    public IReadOnlyList<long> Placed { get; }
}
