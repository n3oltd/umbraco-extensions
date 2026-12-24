using System.Collections.Generic;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IPersonalLinkRecordType {
    Task<IReadOnlyDictionary<string, object>> FetchModelsAsync(string id, string bearerToken);
    string Parameter { get; }
    string ReferenceType { get; }
}
