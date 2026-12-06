using N3O.Umbraco.Cloud.Extensions;
using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Models;
using N3O.Umbraco.Extensions;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms;

public class TagValuesAccessor : ITagValuesAccessor {
    private readonly ICdnClient _cdnClient;

    public TagValuesAccessor(ICdnClient cdnClient) {
        _cdnClient = cdnClient;
    }

    public PublishedTagValues Get(TaggableKind taggableKind) {
        var publishedTagValues = _cdnClient.DownloadSubscriptionContentAsync<PublishedTagValues>(SubscriptionFiles.TagValues,
                                                                                                 JsonSerializers.JsonProvider)
                                           .GetAwaiter()
                                           .GetResult();

        if (publishedTagValues == null) {
            return null;
        }

        var publishedTagDefinitions = _cdnClient.DownloadSubscriptionContentAsync<PublishedTagDefinitions>(SubscriptionFiles.TagDefinitions,
                                                                                                           JsonSerializers.Simple)
                                                .GetAwaiter()
                                                .GetResult();

        var tagValues = new PublishedTagValues();
        tagValues.Entries = publishedTagValues.OrEmpty(x => x.Entries)
                                              .Where(x => publishedTagDefinitions.CanBeUsedOn(x.Key, taggableKind))
                                              .ToList();

        return tagValues;
    }
}
