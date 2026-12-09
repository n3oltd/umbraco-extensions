using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Models;

public class PublishedTagDefinition : PublishedNamedLookup {
    public PublishedNamedLookup Type { get; set; }
    public IEnumerable<PublishedNamedLookup> RestrictedTo { get; set; }
    public IEnumerable<string> Keys { get; set; }
    public PublishedNamedLookup Scope { get; set; }
}