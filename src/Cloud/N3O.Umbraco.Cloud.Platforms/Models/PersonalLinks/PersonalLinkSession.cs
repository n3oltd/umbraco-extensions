using System;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class PersonalLinkSession : Value {
    public PersonalLinkSession(string bearerToken,
                               TimeSpan lifetime,
                               IReadOnlyDictionary<string, string> parameters,
                               IReadOnlyList<PersonalLinkReference> references) {
        BearerToken = bearerToken;
        Lifetime = lifetime;
        Parameters = parameters;
        References = references;
    }

    public string BearerToken { get; }
    public TimeSpan Lifetime { get; }
    public IReadOnlyDictionary<string, string> Parameters { get; }
    public IReadOnlyList<PersonalLinkReference> References { get; }

    protected override IEnumerable<object> GetAtomicValues() {
        yield return BearerToken;
        yield return Lifetime;
        yield return Parameters;
        yield return References;
    }
}
