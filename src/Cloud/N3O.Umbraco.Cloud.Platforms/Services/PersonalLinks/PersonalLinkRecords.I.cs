using System.Collections.Generic;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IPersonalLinkRecords {
    Task<IReadOnlyDictionary<string, object>> GetModelsAsync();
}
