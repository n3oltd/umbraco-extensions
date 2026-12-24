using N3O.Umbraco.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IPersonalLinkRecordType {
    Task<IReadOnlyDictionary<string, object>> FetchModelsAsync(EntityId id, string bearerToken, CancellationToken cancellationToken = default);
    string Parameter { get; }
    string ReferenceType { get; }
}
