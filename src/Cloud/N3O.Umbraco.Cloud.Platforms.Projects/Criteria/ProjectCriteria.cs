using N3O.Umbraco.Attributes;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Criteria;

public class ProjectCriteria {
    [Name("Dimension 1")]
    public IEnumerable<string> Dimension1 { get; set; }

    [Name("Dimension 2")]
    public IEnumerable<string> Dimension2 { get; set; }

    [Name("Dimension 3")]
    public IEnumerable<string> Dimension3 { get; set; }

    [Name("Dimension 4")]
    public IEnumerable<string> Dimension4 { get; set; }
}
