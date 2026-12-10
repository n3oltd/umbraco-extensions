using N3O.Umbraco.Constants;
using N3O.Umbraco.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Extensions;

namespace N3O.Umbraco.Scheduler.Entities;

public class ContentFingerprint : Entity {
    public IReadOnlyDictionary<string, string> Hashes { get; private set; }

    public bool Matches(IReadOnlyDictionary<string, string> hashes) {
        return Hashes.Count == hashes.Count && hashes.All(x => Hashes.GetValueOrDefault(x.Key) == x.Value);
    }

    public void Update(IReadOnlyDictionary<string, string> hashes) {
        Hashes = hashes;
    }

    public static ContentFingerprint Create(Guid contentKey, IReadOnlyDictionary<string, string> hashes) {
        var contentFingerprint = Create<ContentFingerprint>(GetId(contentKey));

        contentFingerprint.Hashes = hashes;

        return contentFingerprint;
    }

    public static EntityId GetId(Guid contentKey) {
        return string.Join(StringSeparators.Data, nameof(ContentFingerprint), contentKey).ToGuid();
    }
}
