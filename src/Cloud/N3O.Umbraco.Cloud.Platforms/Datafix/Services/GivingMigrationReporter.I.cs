using N3O.Umbraco.Cloud.Platforms.Models;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IGivingMigrationReporter {
    GivingMigrationLedgerRes BuildLedger();
    GivingMigrationStatusRes BuildStatus();
    GivingMigrationStatusRes BuildStatus(GivingMigrationPlanRes plan);
}
