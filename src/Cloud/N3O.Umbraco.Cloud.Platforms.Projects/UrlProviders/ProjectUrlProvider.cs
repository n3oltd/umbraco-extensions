using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Platforms.Projects.Lookups;
using N3O.Umbraco.Content;
using System;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using UrlProvider = N3O.Umbraco.UrlProviders.UrlProvider;

namespace N3O.Umbraco.Cloud.Platforms.Projects.UrlProviders;

public class ProjectUrlProvider : UrlProvider {
    public override string Alias => "projectUrlProvider";

    public ProjectUrlProvider(ILogger<ProjectUrlProvider> logger,
                              NewDefaultUrlProvider defaultUrlProvider,
                              IContentCache contentCache)
        : base(logger, defaultUrlProvider, contentCache) { }

    protected override UrlInfo ResolveUrl(IPublishedContent content, UrlMode mode, string culture, Uri current) {
        return TryGetRelocatedUrl(ProjectsSpecialPages.Projects, content, mode, culture, current);
    }
}
