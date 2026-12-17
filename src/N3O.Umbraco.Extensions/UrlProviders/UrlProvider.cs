using Flurl;
using Microsoft.Extensions.Logging;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Extensions;

namespace N3O.Umbraco.UrlProviders;

public abstract class UrlProvider : IUrlProvider {
    private readonly ILogger<UrlProvider> _logger;
    private readonly NewDefaultUrlProvider _defaultUrlProvider;
    private readonly IContentCache _contentCache;

    protected UrlProvider(ILogger<UrlProvider> logger,
                          NewDefaultUrlProvider defaultUrlProvider,
                          IContentCache contentCache) {
        _logger = logger;
        _defaultUrlProvider = defaultUrlProvider;
        _contentCache = contentCache;
    }

    public abstract string Alias { get; }
    
    public UrlInfo GetUrl(IPublishedContent content, UrlMode mode, string culture, Uri current) {
        try {
            return ResolveUrl(content, mode, culture, current);
        } catch (Exception ex) {
            _logger.LogError(ex, "Error executing GetUrl for URL provider");
            
            return null;
        }
    }

    public IEnumerable<UrlInfo> GetOtherUrls(int id, Uri current) {
        try {
            return ResolveOtherUrls(id, current);
        } catch (Exception ex) {
            _logger.LogError(ex, "Error executing GetOtherUrls for URL provider");
            
            return [];
        }
    }
    
    public virtual Task<UrlInfo> GetPreviewUrlAsync(IContent content, string culture, string segment) {
        return _defaultUrlProvider.GetPreviewUrlAsync(content, culture, segment);
    }

    protected virtual IEnumerable<UrlInfo> ResolveOtherUrls(int id, Uri current) => [];
    
    protected abstract UrlInfo ResolveUrl(IPublishedContent content, UrlMode mode, string culture, Uri current);
    
    protected UrlInfo TryGetRelocatedUrl(SpecialContent specialPage,
                                         IPublishedContent content,
                                         UrlMode mode,
                                         string culture,
                                         Uri current) {
        if (content != null && specialPage.RelocatedContentTypeAliases.Contains(content.ContentType.Alias, true)) {
            var page = _contentCache.Special(specialPage);

            if (page == null) {
                return null;
            }

            var urlSegment = GetUrlSegment(content, culture);

            if (!urlSegment.HasValue()) {
                return null;
            }

            var defaultUrl = _defaultUrlProvider.GetUrl(page, mode, culture, current);
            var url = new Url(defaultUrl.Url);

            url.AppendPathSegment(urlSegment);

            return UrlInfo.AsUrl(url.ToString(), Alias, culture);
        }

        return null;
    }

    private string GetUrlSegment(IPublishedContent content, string culture) {
        if (!culture.HasValue() || !content.ContentType.VariesByCulture()) {
            return content.UrlSegment;
        }

        return content.Cultures.TryGetValue(culture, out var cultureInfo) ? cultureInfo.UrlSegment : null;
    }
}
