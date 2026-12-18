using Microsoft.Extensions.Logging;
using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using N3O.Umbraco.Scheduler;
using System;
using System.Linq;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Currency = N3O.Umbraco.Financial.Currency;
using DonationButtonWebhookBodyReq = N3O.Umbraco.Cloud.Platforms.Clients.CustomElementWebhookBodyReqDonationButtonReq;
using PlatformsCurrency = N3O.Umbraco.Cloud.Platforms.Clients.Currency;

namespace N3O.Umbraco.Cloud.Platforms.Notifications;

[SkipDuringSync]
public class DonationButtonPublished : CloudContentPublished {
    private readonly IDonationButtonAllocationAccessor _allocationAccessor;
    private readonly ICdnClient _cdnClient;
    private readonly IContentHelper _contentHelper;
    private readonly IContentTypeService _contentTypeService;
    private readonly Lazy<IContentLocator> _contentLocator;
    private readonly ILookups _lookups;
    private readonly IUmbracoMapper _mapper;

    public DonationButtonPublished(ICloudUrl cloudUrl,
                                   IBackgroundJob backgroundJob,
                                   IDonationButtonAllocationAccessor allocationAccessor,
                                   ICdnClient cdnClient,
                                   IContentHelper contentHelper,
                                   IContentTypeService contentTypeService,
                                   Lazy<IContentLocator> contentLocator,
                                   ILookups lookups,
                                   IUmbracoMapper mapper,
                                   ILogger<DonationButtonPublished> logger)
        : base(cloudUrl, backgroundJob, logger) {
        _allocationAccessor = allocationAccessor;
        _cdnClient = cdnClient;
        _contentHelper = contentHelper;
        _contentTypeService = contentTypeService;
        _contentLocator = contentLocator;
        _lookups = lookups;
        _mapper = mapper;
    }

    protected override bool CanProcess(IContent content) {
        return content.IsDonationButton(_contentTypeService);
    }

    protected override async Task<object> GetBodyAsync(IContent content) {
        var donationButton = _contentLocator.Value.ById<DonationButtonContent>(content.Key);
        var contentProperties = _contentHelper.GetContentProperties(content);
        var allocation = await GetAllocationAsync(donationButton, contentProperties);

        var req = _mapper.Map<DonationButtonContent, DonationButtonWebhookBodyReq>(donationButton, ctx => {
            ctx.Items[DonationButtonWebhookBodyReqMapping.AllocationContext] = allocation;
        });

        return req;
    }

    private async Task<AllocationIntentWithOptionalValueReq> GetAllocationAsync(DonationButtonContent donationButton,
                                                                                 ContentProperties contentProperties) {
        var allocation = await donationButton.FormState
                                             .ToAllocationIntentWithOptionalValueReqAsync(_cdnClient,
                                                                                          includeQurbaniSeason: true);

        if (donationButton.Price > 0) {
            allocation.Value = new MoneyReq();
            allocation.Value.Currency = _lookups.GetAll<Currency>()
                                                .Single(x => x.IsBaseCurrency)
                                                .Code
                                                .ToEnum<PlatformsCurrency>();
            allocation.Value.Amount = (double) donationButton.Price;
        }

        var fundDimensions = await _allocationAccessor.GetFundDimensionsAsync(contentProperties);

        if (fundDimensions.HasValue()) {
            SetFundDimensions(allocation.FundDimensions, fundDimensions);
        }

        if (allocation.Feedback != null) {
            var contentIdCustomField = _allocationAccessor.GetContentIdCustomField(contentProperties);

            allocation.Feedback.New.CustomFields = GetCustomFieldsReq(donationButton, contentIdCustomField);
        }

        return allocation;
    }

    private NewFeedbackIntentCustomFieldsReq GetCustomFieldsReq(DonationButtonContent donationButton,
                                                                string contentIdAlias) {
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

    private void SetFundDimensions(OptionalFundDimensionValuesReq req, IFundDimensionValues fundDimensions) {
        req.Dimension1 = fundDimensions.Dimension1?.Name ?? req.Dimension1;
        req.Dimension2 = fundDimensions.Dimension2?.Name ?? req.Dimension2;
        req.Dimension3 = fundDimensions.Dimension3?.Name ?? req.Dimension3;
        req.Dimension4 = fundDimensions.Dimension4?.Name ?? req.Dimension4;
    }

    protected override string HookId => PlatformsConstants.Webhooks.HookIds.DonationButtons;
}
