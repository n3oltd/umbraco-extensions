using N3O.Umbraco.Extensions;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class ProjectRecordFundDimensions : Value {
    public ProjectRecordFundDimensions(IEnumerable<string> dimension1,
                                       IEnumerable<string> dimension2,
                                       IEnumerable<string> dimension3,
                                       IEnumerable<string> dimension4) {
        Dimension1 = dimension1.OrEmpty().ToList();
        Dimension2 = dimension2.OrEmpty().ToList();
        Dimension3 = dimension3.OrEmpty().ToList();
        Dimension4 = dimension4.OrEmpty().ToList();
    }

    public IReadOnlyList<string> Dimension1 { get; }
    public IReadOnlyList<string> Dimension2 { get; }
    public IReadOnlyList<string> Dimension3 { get; }
    public IReadOnlyList<string> Dimension4 { get; }
}
