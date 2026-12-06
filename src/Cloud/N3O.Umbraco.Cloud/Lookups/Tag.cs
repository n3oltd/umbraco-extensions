using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Extensions;
using N3O.Umbraco.Cloud.Models;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Lookups;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Lookups;

public class Tag : NamedLookup {
    public Tag(string id, string name) : base(id, name) { }
}

[Order(int.MaxValue)]
public abstract class Tags<T> : ApiLookupsCollection<T> where T : Tag {
    private readonly ICdnClient _cdnClient;

    protected Tags(ICdnClient cdnClient) {
        _cdnClient = cdnClient;
    }
    
    protected override async Task<IReadOnlyList<T>> FetchAsync(CancellationToken cancellationToken) {
        var publishedTagDefinitions = await _cdnClient.DownloadSubscriptionContentAsync<PublishedTagDefinitions>(SubscriptionFiles.TagDefinitions,
                                                                                                                 JsonSerializers.Simple,
                                                                                                                 cancellationToken);

        var usableDefinitions = publishedTagDefinitions.OrEmpty(x => x.Definitions)
                                                       .Where(x => x.CanBeUsedOn(TaggableKind));

        var tags = new List<T>();

        foreach (var publishedTagDefinition in usableDefinitions) {
            var tag = CreateTag(publishedTagDefinition);

            tags.Add(tag);
        }

        return tags;
    }

    protected abstract T CreateTag(PublishedTagDefinition publishedTagDefinition);

    protected abstract TaggableKind TaggableKind { get; }
}