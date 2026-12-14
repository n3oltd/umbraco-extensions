using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Options;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Lookups;
using System;
using System.Linq;
using Umbraco.Cms.Core.Mapping;
using Currency = N3O.Umbraco.Financial.Currency;
using PlatformsCurrency = N3O.Umbraco.Cloud.Platforms.Clients.Currency;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class DonationButtonWebhookBodyReqMapping : IMapDefinition {
    public const string FundDimensionsContext = nameof(FundDimensionsContext);

    private readonly ILookups _lookups;
    private readonly IOptions<DonationButtonOptions> _options;

    public DonationButtonWebhookBodyReqMapping(ILookups lookups, IOptions<DonationButtonOptions> options) {
        _lookups = lookups;
        _options = options;
    }

    public void DefineMaps(IUmbracoMapper mapper) {
        mapper.Define<DonationButtonContent, CustomElementWebhookBodyReqDonationButtonReq>(Create, Map);
    }

    private CustomElementWebhookBodyReqDonationButtonReq Create(DonationButtonContent src, MapperContext ctx) {
        return new CustomElementWebhookBodyReqDonationButtonReq();
    }

    private void Map(DonationButtonContent src, CustomElementWebhookBodyReqDonationButtonReq dest, MapperContext ctx) {
        dest.Id = src.Key.ToString();
        dest.Action = WebhookSyncAction.AddOrUpdate;

        dest.AddOrUpdate = new CustomElementReqDonationButtonReq();
        dest.AddOrUpdate.Name = src.Name;
        dest.AddOrUpdate.Activate = true;
        dest.AddOrUpdate.Data = GetDonationButtonReq(src, (FundDimensionValuesReq) ctx.Items[FundDimensionsContext]);
    }

    private DonationButtonReq GetDonationButtonReq(DonationButtonContent src, FundDimensionValuesReq fundDimensions) {
        var formState = new DonationFormStateReq();
        formState.CartItem = GetCartItemReq(src, fundDimensions);

        var req = new DonationButtonReq();
        req.Text = src.ButtonText;
        req.Action = DonationButtonAction.OpenDonationForm;
        req.FormState = formState;

        return req;
    }

    private CartItemReq GetCartItemReq(DonationButtonContent src, FundDimensionValuesReq fundDimensions) {
        var currency = _lookups.GetAll<Currency>().Single(x => x.IsBaseCurrency).Code.ToEnum<PlatformsCurrency>();

        var value = new MoneyReq();
        value.Amount = (double) src.Price;
        value.Currency = currency;

        var feedback = new FeedbackIntentReq();
        feedback.New = new NewFeedbackIntentReq();
        feedback.New.Scheme = src.Scheme.Name;
        feedback.New.CustomFields = GetCustomFieldsReq(src);

        var allocation = new AllocationIntentReq();
        allocation.Type = AllocationType.Feedback;
        allocation.FundDimensions = fundDimensions;
        allocation.Value = value;
        allocation.Feedback = feedback;

        var cartItem = new CartItemReq();
        cartItem.Id = Guid.NewGuid().ToString();
        cartItem.Currency = currency;
        cartItem.Type = CartItemType.NewDonation;
        cartItem.NewDonation = new NewDonationReq();
        cartItem.NewDonation.Allocation = allocation;

        return cartItem;
    }

    private NewFeedbackIntentCustomFieldsReq GetCustomFieldsReq(DonationButtonContent src) {
        var sources = _options.Value.GetSources(src.Content().ContentType.Alias);
        var contentIdAlias = sources?.ContentIdCustomField;

        if (!contentIdAlias.HasValue()) {
            return null;
        }

        var contentId = new NewFeedbackIntentCustomFieldReq();
        contentId.Alias = contentIdAlias;
        contentId.Text = src.Key.ToString();

        var customFields = new NewFeedbackIntentCustomFieldsReq();
        customFields.Entries = [contentId];

        return customFields;
    }
}
