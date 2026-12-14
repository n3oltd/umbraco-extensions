using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Cloud.Platforms.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Data;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Scheduler;
using System;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using DonationButtonWebhookBodyReq = N3O.Umbraco.Cloud.Platforms.Clients.CustomElementWebhookBodyReqDonationButtonReq;

namespace N3O.Umbraco.Cloud.Platforms.Notifications;

[SkipDuringSync]
public class DonationButtonPublished : CloudContentPublished {
    private readonly IContentTypeService _contentTypeService;
    private readonly Lazy<IContentLocator> _contentLocator;
    private readonly Lazy<IExternalValues> _externalValues;
    private readonly IUmbracoMapper _mapper;
    private readonly IOptions<DonationButtonOptions> _options;

    public DonationButtonPublished(ICloudUrl cloudUrl,
                                   IBackgroundJob backgroundJob,
                                   IContentTypeService contentTypeService,
                                   Lazy<IContentLocator> contentLocator,
                                   Lazy<IExternalValues> externalValues,
                                   IUmbracoMapper mapper,
                                   IOptions<DonationButtonOptions> options,
                                   ILogger<DonationButtonPublished> logger)
        : base(cloudUrl, backgroundJob, logger) {
        _contentTypeService = contentTypeService;
        _contentLocator = contentLocator;
        _externalValues = externalValues;
        _mapper = mapper;
        _options = options;
    }

    protected override bool CanProcess(IContent content) {
        return content.IsDonationButton(_contentTypeService);
    }

    protected override async Task<object> GetBodyAsync(IContent content) {
        var donationButton = _contentLocator.Value.ById<DonationButtonContent>(content.Key);
        var fundDimensions = await GetFundDimensionsAsync(donationButton.Content());

        var req = _mapper.Map<DonationButtonContent, DonationButtonWebhookBodyReq>(donationButton, ctx => {
            ctx.Items[DonationButtonWebhookBodyReqMapping.FundDimensionsContext] = fundDimensions;
        });

        return req;
    }

    private async Task<string> GetFundDimensionAsync(IPublishedContent content, string sourceAlias) {
        if (!sourceAlias.HasValue()) {
            return null;
        }

        return await _externalValues.Value.GetAsync<string>(content, sourceAlias);
    }

    private async Task<FundDimensionValuesReq> GetFundDimensionsAsync(IPublishedContent content) {
        var sources = _options.Value.GetSources(content.ContentType.Alias);

        var fundDimensions = new FundDimensionValuesReq();
        fundDimensions.Dimension1 = await GetFundDimensionAsync(content, sources?.FundDimension1);
        fundDimensions.Dimension2 = await GetFundDimensionAsync(content, sources?.FundDimension2);
        fundDimensions.Dimension3 = await GetFundDimensionAsync(content, sources?.FundDimension3);
        fundDimensions.Dimension4 = await GetFundDimensionAsync(content, sources?.FundDimension4);

        return fundDimensions;
    }

    protected override string HookId => PlatformsConstants.Webhooks.HookIds.DonationButtons;
}
