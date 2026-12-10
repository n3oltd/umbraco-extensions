using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Dependencies;

public interface IDependentFinder {
    bool CanFind(DependencyReference reference);
    Task<IReadOnlyList<DependencyReference>> FindAsync(DependencyReference reference,
                                                        CancellationToken cancellationToken);
}
