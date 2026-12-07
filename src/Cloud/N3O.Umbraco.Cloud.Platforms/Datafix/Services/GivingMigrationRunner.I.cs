using N3O.Umbraco.Cloud.Platforms.Models;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IGivingMigrationRunner {
    GivingMigrationRunRes Complete(CompleteGivingMigrationReq req);
    Task<GivingMigrationRunRes> MigrateAsync(MigrateGivingReq req, CancellationToken cancellationToken);
}
