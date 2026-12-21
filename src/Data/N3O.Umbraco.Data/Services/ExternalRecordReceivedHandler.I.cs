using N3O.Umbraco.Data.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Data;

public interface IExternalRecordReceivedHandler {
    Task HandleAsync(ExternalRecord externalRecord, CancellationToken cancellationToken = default);
}
