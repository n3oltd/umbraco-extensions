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
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using N3O.Umbraco.Scheduler;
using System;
using System.Linq;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Currency = N3O.Umbraco.Financial.Currency;
using DonationButtonWebhookBodyReq = N3O.Umbraco.Cloud.Platforms.Clients.CustomElementWebhookBodyReqDonationButtonReq;
using PlatformsCurrency = N3O.Umbraco.Cloud.Platforms.Clients.Currency;

namespace N3O.Umbraco.Cloud.Platforms.Notifications;

[SkipDuringSync]
public class DonationButtonPublished : CloudContentPublished {
    private readonly ICdnClient _cdnClient;
    private readonly IContentTypeService _contentTypeService;
    private readonly Lazy<IContentLocator> _contentLocator;
    private readonly Lazy<IExternalValues> _externalValues;
    private readonly ILookups _lookups;
    private readonly IUmbracoMapper _mapper;
    private readonly IOptions<DonationButtonOptions> _options;

    public DonationButtonPublished(ICloudUrl cloudUrl,
                                   IBackgroundJob backgroundJob,
                                   ICdnClient cdnClient,
                                   IContentTypeService contentTypeService,
                                   Lazy<IContentLocator> contentLocator,
                                   Lazy<IExternalValues> externalValues,
                                   ILookups lookups,
                                   IUmbracoMapper mapper,
                                   IOptions<DonationButtonOptions> options,
                                   ILogger<DonationButtonPublished> logger)
        : base(cloudUrl, backgroundJob, logger) {
        _cdnClient = cdnClient;
        _contentTypeService = contentTypeService;
        _contentLocator = contentLocator;
        _externalValues = externalValues;
        _lookups = lookups;
        _mapper = mapper;
        _options = options;
    }

    protected override bool CanProcess(IContent content) {
        return content.IsDonationButton(_contentTypeService);
    }

    protected override async Task<object> GetBodyAsync(IContent content) {
        var donationButton = _contentLocator.Value.ById<DonationButtonContent>(content.Key);
        var allocation = await GetAllocationAsync(donationButton);

        var req = _mapper.Map<DonationButtonContent, DonationButtonWebhookBodyReq>(donationButton, ctx => {
            ctx.Items[DonationButtonWebhookBodyReqMapping.AllocationContext] = allocation;
        });

        return req;
    }

    private async Task<AllocationIntentWithOptionalValueReq> GetAllocationAsync(DonationButtonContent donationButton) {
        var sources = _options.Value.GetSources(donationButton.Content().ContentType.Alias);

        var allocation = await donationButton.FormState.ToAllocationIntentWithOptionalValueReqAsync(_cdnClient, true);

        if (donationButton.Price > 0) {
            allocation.Value = new MoneyReq();
            allocation.Value.Currency = _lookups.GetAll<Currency>()
                                                .Single(x => x.IsBaseCurrency)
                                                .Code
                                                .ToEnum<PlatformsCurrency>();
            allocation.Value.Amount = (double) donationButton.Price;
        }

        await SetFundDimensionsAsync(donationButton.Content(), sources, allocation.FundDimensions);

        if (allocation.Feedback != null) {
            allocation.Feedback.New.CustomFields = GetCustomFieldsReq(donationButton, sources);
        }

        return allocation;
    }

    private NewFeedbackIntentCustomFieldsReq GetCustomFieldsReq(DonationButtonContent donationButton,
                                                                DonationButtonSources sources) {
        var contentIdAlias = sources?.ContentIdCustomField;

        if (!contentIdAlias.HasValue()) {
            return null;
        }

        var contentId = new NewFeedbackIntentCustomFieldReq();
        contentId.Alias = contentIdAlias;
        contentId.Text = donationButton.Key.ToString();

        var customFields = new NewFeedbackIntentCustomFieldsReq();
        customFields.Entries = [contentId];

        return customFields;
    }

    private async Task<string> GetFundDimensionAsync<T>(IPublishedContent content,
                                                        string sourceAlias,
                                                        string formStateValue)
        where T : FundDimensionValue<T> {
        if (!sourceAlias.HasValue()) {
            return formStateValue;
        }

        var value = await _externalValues.Value.GetAsync<string>(content, sourceAlias);

        if (!value.HasValue()) {
            return formStateValue;
        }

        var fundDimension = _lookups.FindByName<T>(value).SingleOrDefault();

        return fundDimension?.Name;
    }

    private async Task SetFundDimensionsAsync(IPublishedContent content,
                                              DonationButtonSources sources,
                                              OptionalFundDimensionValuesReq fundDimensions) {
        fundDimensions.Dimension1 = await GetFundDimensionAsync<FundDimension1Value>(content,
                                                                                     sources?.FundDimension1,
                                                                                     fundDimensions.Dimension1);

        fundDimensions.Dimension2 = await GetFundDimensionAsync<FundDimension2Value>(content,
                                                                                     sources?.FundDimension2,
                                                                                     fundDimensions.Dimension2);

        fundDimensions.Dimension3 = await GetFundDimensionAsync<FundDimension3Value>(content,
                                                                                     sources?.FundDimension3,
                                                                                     fundDimensions.Dimension3);

        fundDimensions.Dimension4 = await GetFundDimensionAsync<FundDimension4Value>(content,
                                                                                     sources?.FundDimension4,
                                                                                     fundDimensions.Dimension4);
    }

    protected override string HookId => PlatformsConstants.Webhooks.HookIds.DonationButtons;
}
