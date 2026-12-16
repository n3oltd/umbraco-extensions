using N3O.Umbraco.Lookups;
using System.Collections.Generic;

namespace N3O.Umbraco.Content;

public class SpecialContent : NamedLookup {
    public SpecialContent(string id, string name, string urlSettingsPropertyAlias)
        : this(id, name, urlSettingsPropertyAlias, []) { }

    public SpecialContent(string id,
                          string name,
                          string urlSettingsPropertyAlias,
                          params string[] relocatedContentTypeAliases)
        : base(id, name) {
        UrlSettingsPropertyAlias = urlSettingsPropertyAlias;
        RelocatedContentTypeAliases = relocatedContentTypeAliases;
    }
    
    public IReadOnlyList<string> RelocatedContentTypeAliases { get; }
    public string UrlSettingsPropertyAlias { get; }
}

public interface ISpecialContents { }

public class SpecialContents : DistributedLookupsCollection<SpecialContent, ISpecialContents> { }
