using N3O.Umbraco.DataTypes;
using System;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace N3O.Umbraco.Cloud.Platforms;

public static class PlatformsDataTypes {
    public static IDataType Find(IDataTypeService dataTypeService,
                                 IDataTypeEditor dataTypeEditor,
                                 Guid key,
                                 string name) {
        return dataTypeService.GetAsync(key).GetAwaiter().GetResult() ?? dataTypeEditor.Find(name);
    }
}
