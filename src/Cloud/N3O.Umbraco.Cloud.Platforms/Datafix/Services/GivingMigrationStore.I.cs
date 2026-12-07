using N3O.Umbraco.Cloud.Platforms.Models;
using System;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IGivingMigrationStore {
    void AppendLedger(IEnumerable<GivingMigrationLedgerEntry> entries);
    void DeleteLockSnapshot();
    void DeletePlan();
    IReadOnlyList<GivingMigrationLedgerEntry> GetLedger();
    IReadOnlyDictionary<string, IReadOnlyList<string>> GetLockSnapshot();
    IReadOnlyDictionary<string, Guid> GetPlaceholderMedia();
    GivingMigrationPersistedPlanRes GetPlan();
    void SaveLockSnapshot(IReadOnlyDictionary<string, IReadOnlyList<string>> snapshot);
    void SavePlaceholderMedia(IReadOnlyDictionary<string, Guid> media);
    GivingMigrationPersistedPlanRes SavePlan(GivingMigrationPlanRes plan);
}
