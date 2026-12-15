using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using System;
using Umbraco.Cms.Core.Mapping;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class DonationButtonWebhookBodyReqMapping : IMapDefinition {
    public const string AllocationContext = nameof(AllocationContext);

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
        dest.AddOrUpdate.Data = GetDonationButtonReq(src, (AllocationIntentReq) ctx.Items[AllocationContext]);
    }

    private DonationButtonReq GetDonationButtonReq(DonationButtonContent src, AllocationIntentReq allocation) {
        var formState = new DonationFormStateReq();
        formState.CartItem = GetCartItemReq(allocation);

        var req = new DonationButtonReq();
        req.Text = src.ButtonText;
        req.Action = DonationButtonAction.OpenDonationForm;
        req.FormState = formState;

        return req;
    }

    private CartItemReq GetCartItemReq(AllocationIntentReq allocation) {
        var cartItem = new CartItemReq();
        cartItem.Id = Guid.NewGuid().ToString();
        cartItem.Currency = allocation.Value.Currency;
        cartItem.Type = CartItemType.NewDonation;
        cartItem.NewDonation = new NewDonationReq();
        cartItem.NewDonation.Allocation = allocation;

        return cartItem;
    }
}
