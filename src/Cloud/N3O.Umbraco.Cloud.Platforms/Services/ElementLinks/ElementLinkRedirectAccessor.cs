using Microsoft.AspNetCore.Http;
using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Models;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Content;
using N3O.Umbraco.ContentFinders;
using N3O.Umbraco.Context;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Lookups;
using N3O.Umbraco.Utilities;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public class ElementLinkRedirectAccessor : IElementLinkRedirectAccessor {
    private const string CampaignParameter = "campaign";
    private const string OfferingParameter = "offering";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IContentCache _contentCache;
    private readonly ICultureAccessor _cultureAccessor;
    private readonly ICdnClient _cdnClient;
    private readonly IUrlBuilder _urlBuilder;

    public ElementLinkRedirectAccessor(IHttpContextAccessor httpContextAccessor,
                                       IContentCache contentCache,
                                       ICultureAccessor cultureAccessor,
                                       ICdnClient cdnClient,
                                       IUrlBuilder urlBuilder) {
        _httpContextAccessor = httpContextAccessor;
        _contentCache = contentCache;
        _cultureAccessor = cultureAccessor;
        _cdnClient = cdnClient;
        _urlBuilder = urlBuilder;
    }

    public async Task<GetPageResult> GetAsync(CancellationToken cancellationToken = default) {
        if (_httpContextAccessor.HttpContext == null) {
            return null;
        }

        var key = nameof(ElementLinkRedirectAccessor);

        if (!_httpContextAccessor.HttpContext.Items.ContainsKey(key)) {
            var requestUri = _httpContextAccessor.HttpContext.Request.Uri();

            _httpContextAccessor.HttpContext.Items[key] = await GetAsync(requestUri, cancellationToken);
        }

        return (GetPageResult) _httpContextAccessor.HttpContext.Items[key];
    }

    private async Task<GetPageResult> GetAsync(Uri requestUri, CancellationToken cancellationToken) {
        if (!ElementLink.IsElementLinkPath(requestUri)) {
            return null;
        }

        var elementLink = ElementLink.FromUri(requestUri);

        if (elementLink == null) {
            return GetPageResult.ForRedirect(GetDonatePath(), true);
        }

        var campaignId = elementLink.GetParameter(CampaignParameter);
        var offeringId = elementLink.GetParameter(OfferingParameter);
        string url = null;

        if (campaignId.HasValue() || offeringId.HasValue()) {
            var campaigns = await GetCampaignsAsync(cancellationToken);

            if (campaigns.Error || campaigns.NotFound) {
                return GetPageResult.ForError();
            }

            var publishedUrl = offeringId.HasValue()
                                   ? GetOfferingUrl(campaigns.Content, offeringId)
                                   : GetCampaignUrl(campaigns.Content, campaignId);

            url = publishedUrl.RebaseOnSiteRoot(_urlBuilder);
        }

        return GetPageResult.ForRedirect($"{url ?? GetDonatePath()}{elementLink.GetFragment()}", true);
    }

    private Task<PublishedContentResult<PublishedCampaigns>> GetCampaignsAsync(CancellationToken cancellationToken) {
        return _cdnClient.DownloadPublishedContentAsync<PublishedCampaigns>(PublishedFileKinds.Subscription,
                                                                            SubscriptionFiles.Campaigns.Filename,
                                                                            JsonSerializers.JsonProvider,
                                                                            cancellationToken);
    }

    private Uri GetCampaignUrl(PublishedCampaigns campaigns, string campaignId) {
        return campaigns.OrEmpty(x => x.Campaigns).FirstOrDefault(x => x.Id == campaignId)?.Url;
    }

    private string GetDonatePath() {
        var culture = _cultureAccessor.GetCulture();

        return SpecialContentPathParser.GetPath(_contentCache, SpecialPages.Donate, culture) ?? "/";
    }

    private Uri GetOfferingUrl(PublishedCampaigns campaigns, string offeringId) {
        foreach (var campaign in campaigns.OrEmpty(x => x.Campaigns)) {
            var offering = campaign.Offerings.OrEmpty().FirstOrDefault(x => x.Id == offeringId);

            if (offering == null) {
                continue;
            }

            return campaign.Type == CampaignType.Giving ? campaign.Url : offering.Url;
        }

        return null;
    }
}
