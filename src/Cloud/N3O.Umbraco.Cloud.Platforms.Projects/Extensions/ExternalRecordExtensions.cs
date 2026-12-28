using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Data.Entities;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Extensions;

public static class ExternalRecordExtensions {
    public static ProjectRecord ToProjectRecord(this ExternalRecord externalRecord) {
        var data = externalRecord.Data;
        var name = data.Value<string>("name");
        var location = data.Value<string>("location");
        var theme = data.Value<string>("theme");
        var stipulations = data["stipulations"]?.ToObject<IEnumerable<string>>();
        var fundDimensions = data["fundDimensions"]?.ToObject<ProjectRecordFundDimensions>() ??
                             new ProjectRecordFundDimensions(null, null, null, null);
        var schemes = data["schemes"]?.ToObject<IEnumerable<ProjectRecordScheme>>();

        return new ProjectRecord(name,
                                 externalRecord.IsPublished,
                                 location,
                                 theme,
                                 stipulations,
                                 fundDimensions,
                                 schemes);
    }
}
