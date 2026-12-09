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
        var publishedTagValues = Download<PublishedTagValues>(SubscriptionFiles.TagValues,
                                                              JsonSerializers.JsonProvider);

        if (publishedTagValues == null) {
            return null;
        }

        var publishedTagDefinitions = Download<PublishedTagDefinitions>(SubscriptionFiles.TagDefinitions,
                                                                        JsonSerializers.Simple);

        var tagValues = new PublishedTagValues();
        tagValues.Entries = publishedTagValues.OrEmpty(x => x.Entries)
                                              .Where(x => publishedTagDefinitions.CanBeUsedOn(x.Key, taggableKind))
                                              .ToList();

        return tagValues;
    }

    private T Download<T>(SubscriptionFile subscriptionFile, JsonSerializer jsonSerializer) {
        return _cdnClient.DownloadSubscriptionContentAsync<T>(subscriptionFile, jsonSerializer)
                         .GetAwaiter()
                         .GetResult();
    }
}
