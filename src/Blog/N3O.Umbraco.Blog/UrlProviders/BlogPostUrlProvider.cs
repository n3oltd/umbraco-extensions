using Microsoft.Extensions.Logging;
using N3O.Umbraco.Blog.Content;
using N3O.Umbraco.Blog.Lookups;
using N3O.Umbraco.Content;
using System;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using UrlProvider = N3O.Umbraco.UrlProviders.UrlProvider;

namespace N3O.Umbraco.Blog.UrlProviders;

public class BlogPostUrlProvider : UrlProvider {
    public override string Alias => "blogPostUrlProvider";

    private static readonly string BlogPostAlias = AliasHelper<BlogPostContent>.ContentTypeAlias();

    public BlogPostUrlProvider(ILogger<BlogPostUrlProvider> logger,
                               NewDefaultUrlProvider defaultUrlProvider,
                               IContentCache contentCache)
        : base(logger, defaultUrlProvider, contentCache) { }

    protected override UrlInfo ResolveUrl(IPublishedContent content, UrlMode mode, string culture, Uri current) {
        return TryGetRelocatedUrl(BlogSpecialPages.Blog, BlogPostAlias, content, mode, culture, current);
    }
}
