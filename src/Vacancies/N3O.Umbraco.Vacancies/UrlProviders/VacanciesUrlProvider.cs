using Microsoft.Extensions.Logging;
using N3O.Umbraco.Content;
using N3O.Umbraco.Vacancies.Lookups;
using System;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using UrlProvider = N3O.Umbraco.UrlProviders.UrlProvider;

namespace N3O.Umbraco.Vacancies.UrlProviders;

public class VacanciesUrlProvider : UrlProvider {
    public override string Alias => "vacanciesUrlProvider";

    public VacanciesUrlProvider(ILogger<VacanciesUrlProvider> logger,
                                NewDefaultUrlProvider defaultUrlProvider,
                                IContentCache contentCache)
        : base(logger, defaultUrlProvider, contentCache) { }

    protected override UrlInfo ResolveUrl(IPublishedContent content, UrlMode mode, string culture, Uri current) {
        return TryGetRelocatedUrl(VacanciesSpecialPages.Vacancies, content, mode, culture, current);
    }
}
