using N3O.Umbraco.Entities;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class PersonalLinkReference : Value {
    public PersonalLinkReference(string type, EntityId id) {
        Type = type;
        Id = id;
    }

    public string Type { get; }
    public EntityId Id { get; }

    protected override IEnumerable<object> GetAtomicValues() {
        yield return Type;
        yield return Id;
    }
}
