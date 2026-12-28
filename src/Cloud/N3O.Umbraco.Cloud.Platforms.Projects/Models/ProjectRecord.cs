using N3O.Umbraco.Extensions;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class ProjectRecord : Value {
    public ProjectRecord(string name,
                         bool isPublished,
                         ProjectRecordFundDimensions fundDimensions,
                         IEnumerable<ProjectRecordScheme> schemes) {
        Name = name;
        IsPublished = isPublished;
        FundDimensions = fundDimensions;
        Schemes = schemes.OrEmpty().ToList();
    }

    public string Name { get; }
    public bool IsPublished { get; }
    public ProjectRecordFundDimensions FundDimensions { get; }
    public IReadOnlyList<ProjectRecordScheme> Schemes { get; }
}
