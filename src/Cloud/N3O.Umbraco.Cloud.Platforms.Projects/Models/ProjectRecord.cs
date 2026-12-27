using N3O.Umbraco.Extensions;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class ProjectRecord : Value {
    public ProjectRecord(string name,
                         bool isPublished,
                         string location,
                         string theme,
                         IEnumerable<string> stipulations,
                         ProjectRecordFundDimensions fundDimensions,
                         IEnumerable<ProjectRecordScheme> schemes) {
        Name = name;
        IsPublished = isPublished;
        Location = location;
        Theme = theme;
        Stipulations = stipulations.OrEmpty().ToList();
        FundDimensions = fundDimensions;
        Schemes = schemes.OrEmpty().ToList();
    }

    public string Name { get; }
    public bool IsPublished { get; }
    public string Location { get; }
    public string Theme { get; }
    public IReadOnlyList<string> Stipulations { get; }
    public ProjectRecordFundDimensions FundDimensions { get; }
    public IReadOnlyList<ProjectRecordScheme> Schemes { get; }
}
