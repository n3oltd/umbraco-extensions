using Microsoft.Extensions.Logging;
using N3O.Umbraco.Content;
using N3O.Umbraco.Events.Lookups;
using System;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using UrlProvider = N3O.Umbraco.UrlProviders.UrlProvider;

namespace N3O.Umbraco.Events.UrlProviders;

public class EventUrlProvider : UrlProvider {
    public override string Alias => "eventUrlProvider";

    public EventUrlProvider(ILogger<EventUrlProvider> logger,
                            NewDefaultUrlProvider defaultUrlProvider,
                            IContentCache contentCache)
        : base(logger, defaultUrlProvider, contentCache) { }

    protected override UrlInfo ResolveUrl(IPublishedContent content, UrlMode mode, string culture, Uri current) {
        return TryGetRelocatedUrl(EventsSpecialPages.Events, content, mode, culture, current);
    }
}
