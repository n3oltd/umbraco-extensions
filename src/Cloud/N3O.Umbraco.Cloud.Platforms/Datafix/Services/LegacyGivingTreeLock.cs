using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using UmbracoSecurity = Umbraco.Cms.Core.Constants.Security;

namespace N3O.Umbraco.Cloud.Platforms;

public class LegacyGivingTreeLock : ILegacyGivingTreeLock {
    private readonly ILegacyGivingTreeReader _reader;
    private readonly IGivingMigrationStore _store;
    private readonly IContentTypeService _contentTypeService;
    private readonly ILogger<LegacyGivingTreeLock> _logger;

    public LegacyGivingTreeLock(ILegacyGivingTreeReader reader,
                                IGivingMigrationStore store,
                                IContentTypeService contentTypeService,
                                ILogger<LegacyGivingTreeLock> logger) {
        _reader = reader;
        _store = store;
        _contentTypeService = contentTypeService;
        _logger = logger;
    }

    public GivingMigrationLockRes GetStatus() {
        var res = new GivingMigrationLockRes();
        var open = new List<string>();
        var locked = new List<string>();

        var legacyAliases = GivingMigrationContent.GetLegacyAliases(_reader);

        foreach (var contentType in GetContentTypesToLock()) {
            if (AllowsLegacy(contentType, legacyAliases)) {
                open.Add(contentType.Alias);
            } else {
                locked.Add(contentType.Alias);
            }
        }

        res.Locked = locked.Count > 0 && open.Count == 0;

        if (locked.Count == 0 && open.Count == 0) {
            res.Message = "No legacy giving content types are present, so there is nothing to lock";
        }

        res.LockedContentTypes = [];
        res.AlreadyLockedContentTypes = locked.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();

        return res;
    }

    public GivingMigrationLockRes Lock() {
        var res = new GivingMigrationLockRes();
        var locked = new List<string>();
        var alreadyLocked = new List<string>();
        var failed = new List<string>();
        var snapshot = new Dictionary<string, IReadOnlyList<string>>(_store.GetLockSnapshot(),
                                                                    StringComparer.OrdinalIgnoreCase);

        var legacyAliases = GivingMigrationContent.GetLegacyAliases(_reader);

        foreach (var contentType in GetContentTypesToLock()) {
            var removed = contentType.AllowedContentTypes.OrEmpty()
                                     .Where(x => legacyAliases.Contains(x.Alias))
                                     .OrderBy(x => x.SortOrder)
                                     .Select(x => x.Alias)
                                     .ToList();

            if (removed.Count == 0) {
                alreadyLocked.Add(contentType.Alias);

                continue;
            }

            var previous = snapshot.GetValueOrDefault(contentType.Alias);

            snapshot[contentType.Alias] = previous.OrEmpty()
                                                  .Concat(removed)
                                                  .Distinct(StringComparer.OrdinalIgnoreCase)
                                                  .ToList();

            _store.SaveLockSnapshot(snapshot);

            contentType.AllowedContentTypes = Resequence(contentType.AllowedContentTypes
                                                                    .Where(x => !legacyAliases.Contains(x.Alias)));

            var problem = Save(contentType);

            if (problem != null) {
                if (previous == null) {
                    snapshot.Remove(contentType.Alias);
                } else {
                    snapshot[contentType.Alias] = previous;
                }

                _store.SaveLockSnapshot(snapshot);

                failed.Add(problem);

                continue;
            }

            locked.Add(contentType.Alias);
        }

        res.Locked = failed.Count == 0 && (locked.Count > 0 || alreadyLocked.Count > 0);

        if (failed.Count > 0) {
            res.Message = "Some content types could not be saved, so the legacy giving tree is not fully locked";
        } else if (!res.Locked) {
            res.Message = "No legacy giving content types are present, so there was nothing to lock";
        }

        res.LockedContentTypes = locked.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
        res.AlreadyLockedContentTypes = alreadyLocked.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
        res.FailedContentTypes = failed.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();

        return res;
    }

    public GivingMigrationLockRes Unlock() {
        var snapshot = _store.GetLockSnapshot();
        var restored = new List<string>();
        var unrestored = new List<string>();
        var failed = new List<string>();
        var remaining = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in snapshot) {
            var contentType = _contentTypeService.Get(pair.Key);

            if (contentType == null) {
                unrestored.AddRange(pair.Value);

                continue;
            }

            contentType.AllowedContentTypes = Resequence(contentType.AllowedContentTypes
                                                                    .OrEmpty()
                                                                    .Concat(BuildAllowed(pair.Value, unrestored)));

            var problem = Save(contentType);

            if (problem != null) {
                failed.Add(problem);
                remaining[pair.Key] = pair.Value;

                continue;
            }

            restored.Add(contentType.Alias);
        }

        if (remaining.Count > 0) {
            _store.SaveLockSnapshot(remaining);
        } else {
            _store.DeleteLockSnapshot();
        }

        var res = new GivingMigrationLockRes();
        res.Locked = false;
        res.LockedContentTypes = [];
        res.AlreadyLockedContentTypes = [];
        res.RestoredContentTypes = restored.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
        res.UnrestoredContentTypes = unrestored.Distinct().OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
        res.FailedContentTypes = failed.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();

        if (failed.Count > 0) {
            res.Message = "Some content types could not be saved, so their allowed children were not restored and " +
                          "remain in the snapshot";
        } else if (unrestored.Count > 0) {
            res.Message = "Some allowed children no longer exist and could not be restored, and the snapshot has " +
                          "now been deleted";
        }

        return res;
    }

    private static IReadOnlyList<ContentTypeSort> Resequence(IEnumerable<ContentTypeSort> allowed) {
        var resequenced = new List<ContentTypeSort>();

        foreach (var entry in allowed.DistinctBy(x => x.Alias)) {
            resequenced.Add(new ContentTypeSort(entry.Key, resequenced.Count, entry.Alias));
        }

        return resequenced;
    }

    private string Save(IContentType contentType) {
        try {
            var attempt = _contentTypeService.UpdateAsync(contentType, UmbracoSecurity.SuperUserKey)
                                             .GetAwaiter()
                                             .GetResult();

            return attempt.Success ? null : contentType.Alias + ": " + attempt.Result;
        } catch (Exception ex) {
            _logger.LogError(ex, "Could not save content type {ContentTypeAlias}", contentType.Alias);

            return contentType.Alias + ": " + ex.Message;
        }
    }

    private IReadOnlyList<ContentTypeSort> BuildAllowed(IEnumerable<string> aliases, ICollection<string> unrestored) {
        var allowed = new List<ContentTypeSort>();

        foreach (var alias in aliases) {
            var child = _contentTypeService.Get(alias);

            if (child == null) {
                unrestored.Add(alias);

                continue;
            }

            allowed.Add(new ContentTypeSort(child.Key, allowed.Count, child.Alias));
        }

        return allowed;
    }

    private IReadOnlyList<IContentType> GetContentTypesToLock() {
        var formContentTypes = _reader.GetFormContentTypes();

        var formAliases = formContentTypes.Select(x => x.Alias)
                                          .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var contentTypes = new Dictionary<string, IContentType>(StringComparer.OrdinalIgnoreCase);

        foreach (var contentType in formContentTypes) {
            contentTypes[contentType.Alias] = contentType;
        }

        foreach (var alias in _store.GetLockSnapshot().Keys) {
            if (contentTypes.ContainsKey(alias)) {
                continue;
            }

            var contentType = _contentTypeService.Get(alias);

            if (contentType != null) {
                contentTypes[alias] = contentType;
            }
        }

        foreach (var contentType in _contentTypeService.GetAll()) {
            if (contentTypes.ContainsKey(contentType.Alias)) {
                continue;
            }

            var allowed = contentType.AllowedContentTypes;

            if (allowed != null && allowed.Any(x => formAliases.Contains(x.Alias))) {
                contentTypes[contentType.Alias] = contentType;
            }
        }

        return contentTypes.Values.ToList();
    }

    private static bool AllowsLegacy(IContentType contentType, IReadOnlyCollection<string> legacyAliases) {
        return contentType.AllowedContentTypes.OrEmpty().Any(x => legacyAliases.Contains(x.Alias));
    }
}
