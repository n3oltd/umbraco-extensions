using AsyncKeyedLock;
using N3O.Umbraco.Dependencies;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Json;
using N3O.Umbraco.Scheduler.Entities;
using N3O.Umbraco.Utilities;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Extensions;

namespace N3O.Umbraco.Scheduler.Notifications;

public class RaiseContentChanges : INotificationAsyncHandler<ContentPublishedNotification>,
                                   INotificationAsyncHandler<ContentUnpublishedNotification>,
                                   INotificationAsyncHandler<ContentMovedToRecycleBinNotification>,
                                   INotificationAsyncHandler<ContentDeletedNotification> {
    private const string Invariant = "*";

    private readonly IDependencyChanges _dependencyChanges;
    private readonly IJsonProvider _jsonProvider;
    private readonly AsyncKeyedLocker<string> _locker;
    private readonly IRepository<ContentFingerprint> _repository;

    public RaiseContentChanges(IDependencyChanges dependencyChanges,
                               IJsonProvider jsonProvider,
                               AsyncKeyedLocker<string> locker,
                               IRepository<ContentFingerprint> repository) {
        _dependencyChanges = dependencyChanges;
        _jsonProvider = jsonProvider;
        _locker = locker;
        _repository = repository;
    }

    public async Task HandleAsync(ContentPublishedNotification notification, CancellationToken cancellationToken) {
        foreach (var content in notification.PublishedEntities) {
            var hashes = GetHashes(content);
            var lockKey = LockKey.Generate<RaiseContentChanges>(content.Key);

            using (await _locker.LockAsync(lockKey, cancellationToken)) {
                var id = ContentFingerprint.GetId(content.Key);
                var contentFingerprint = await _repository.GetAsync(id, cancellationToken);

                if (contentFingerprint == null) {
                    await _repository.InsertAsync(ContentFingerprint.Create(content.Key, hashes));

                    Raise(content);
                } else if (!contentFingerprint.Matches(hashes)) {
                    contentFingerprint.Update(hashes);

                    await _repository.UpdateAsync(contentFingerprint);

                    Raise(content);
                }
            }
        }
    }

    public async Task HandleAsync(ContentUnpublishedNotification notification, CancellationToken cancellationToken) {
        await RemoveAsync(notification.UnpublishedEntities, true, cancellationToken);
    }

    public async Task HandleAsync(ContentMovedToRecycleBinNotification notification,
                                  CancellationToken cancellationToken) {
        await RemoveAsync(notification.MoveInfoCollection.Select(x => x.Entity), true, cancellationToken);
    }

    public async Task HandleAsync(ContentDeletedNotification notification, CancellationToken cancellationToken) {
        await RemoveAsync(notification.DeletedEntities, false, cancellationToken);
    }

    private string GetHash(IContent content, string culture, IEnumerable<IProperty> properties) {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        values[nameof(content.Name)] = content.GetPublishName(culture);

        foreach (var property in properties) {
            values[property.Alias] = property.GetValue(culture, null, true);
        }

        return _jsonProvider.SerializeObject(values, Formatting.None).Sha256();
    }

    private IReadOnlyDictionary<string, string> GetHashes(IContent content) {
        var hashes = new Dictionary<string, string>();
        var invariantProperties = content.Properties.Where(x => !x.PropertyType.VariesByCulture());
        var variantProperties = content.Properties.Where(x => x.PropertyType.VariesByCulture()).ToList();

        hashes[Invariant] = GetHash(content, null, invariantProperties);

        foreach (var culture in content.PublishedCultures) {
            hashes[culture] = GetHash(content, culture, variantProperties);
        }

        return hashes;
    }

    private void Raise(IContent content) {
        var reference = new DependencyReference(ContentDependencyKinds.Document, content.Key.ToString());

        _dependencyChanges.Raise(reference, true);
    }

    private async Task RemoveAsync(IEnumerable<IContent> entities, bool raise, CancellationToken cancellationToken) {
        foreach (var content in entities) {
            var lockKey = LockKey.Generate<RaiseContentChanges>(content.Key);

            using (await _locker.LockAsync(lockKey, cancellationToken)) {
                var id = ContentFingerprint.GetId(content.Key);
                var contentFingerprint = await _repository.GetAsync(id, cancellationToken);

                if (contentFingerprint != null) {
                    await _repository.DeleteAsync(contentFingerprint);
                }
            }

            if (raise) {
                Raise(content);
            }
        }
    }
}
