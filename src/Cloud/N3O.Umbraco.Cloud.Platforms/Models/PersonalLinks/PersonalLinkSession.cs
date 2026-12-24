using System;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class PersonalLinkSession : Value {
    public PersonalLinkSession(string bearerToken, TimeSpan lifetime, IReadOnlyList<PersonalLinkReference> references) {
        BearerToken = bearerToken;
        Lifetime = lifetime;
        References = references;
    }

    public string BearerToken { get; }
    public TimeSpan Lifetime { get; }
    public IReadOnlyList<PersonalLinkReference> References { get; }

    protected override IEnumerable<object> GetAtomicValues() {
        yield return BearerToken;
        yield return Lifetime;
        yield return References;
    }
}
