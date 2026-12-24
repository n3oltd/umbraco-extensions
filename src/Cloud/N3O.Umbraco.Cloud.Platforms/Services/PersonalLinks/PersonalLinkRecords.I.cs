using System.Collections.Generic;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IPersonalLinkRecords {
    Task<T> GetAsync<T>(string model) where T : class;
    Task<IReadOnlyDictionary<string, object>> GetModelsAsync();
    Task<bool> IsUnavailableAsync();
}
