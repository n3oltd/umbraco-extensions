using N3O.Umbraco.Cloud.Platforms.Models;
using System;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IGivingMigrationWriter {
    GivingMigrationRunItemRes CreateCampaign(GivingMigrationCampaignRes plan,
                                             Guid containerId,
                                             GivingPlaceholders placeholders,
                                             ICollection<GivingMigrationLedgerEntry> ledger);
    GivingMigrationRunItemRes CreateCrossSell(GivingMigrationCrossSellRes plan,
                                              Guid containerId,
                                              GivingPlaceholders placeholders,
                                              ICollection<GivingMigrationLedgerEntry> ledger);
    GivingMigrationRunItemRes CreateMissingOfferings(GivingMigrationCampaignRes plan,
                                                     IReadOnlyCollection<Guid> migratedOptionIds,
                                                     GivingPlaceholders placeholders,
                                                     ICollection<GivingMigrationLedgerEntry> ledger);
    Guid? EnsureCrossSellsContainerId(out string problem);
    Guid? GetCampaignsContainerId();
    GivingMigrationRunItemRes PublishOfferings(GivingMigrationCampaignRes plan);
}
