using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IPersonalLinkRecords {
    Task<T> GetAsync<T>(string model, CancellationToken cancellationToken = default) where T : class;
    Task<IReadOnlyDictionary<string, object>> GetModelsAsync(CancellationToken cancellationToken = default);
}
