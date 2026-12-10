using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Dependencies;

public interface IDependentHandler {
    bool CanHandle(DependencyReference reference);
    Task HandleAsync(DependencyReference reference, CancellationToken cancellationToken);
}
