using Microsoft.Extensions.Logging;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Dependencies;
using N3O.Umbraco.Entities;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;

namespace N3O.Umbraco.Data.ChangeFeeds;

public class ExternalRecordFeed : ChangeFeed<ExternalRecord> {
    private readonly IDependencyChanges _dependencyChanges;

    public ExternalRecordFeed(ILogger<ExternalRecordFeed> logger, IDependencyChanges dependencyChanges)
        : base(logger) {
        _dependencyChanges = dependencyChanges;
    }

    protected override Task ProcessChangeAsync(EntityChange<ExternalRecord> entityChange) {
        if (HasChanged(entityChange)) {
            var externalRecord = entityChange.SessionEntity ?? entityChange.DatabaseEntity;
            var reference = ExternalRecord.GetDependencyReference(externalRecord.Source, externalRecord.Key);

            _dependencyChanges.Raise(reference);
        }

        return Task.CompletedTask;
    }

    private bool HasChanged(EntityChange<ExternalRecord> entityChange) {
        if (entityChange.Operation == EntityOperations.Update) {
            return !JToken.DeepEquals(entityChange.SessionEntity.Data, entityChange.DatabaseEntity?.Data);
        } else {
            return true;
        }
    }
}
