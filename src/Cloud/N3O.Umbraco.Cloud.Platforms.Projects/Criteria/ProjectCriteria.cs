using N3O.Umbraco.Attributes;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Criteria;

public class ProjectCriteria {
    [Name("Locations")]
    public IEnumerable<string> Locations { get; set; }

    [Name("Stipulations")]
    public IEnumerable<string> Stipulations { get; set; }

    [Name("Themes")]
    public IEnumerable<string> Themes { get; set; }
}
