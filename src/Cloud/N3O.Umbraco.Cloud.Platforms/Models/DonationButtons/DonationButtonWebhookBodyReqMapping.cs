using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using Umbraco.Cms.Core.Mapping;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class DonationButtonWebhookBodyReqMapping : IMapDefinition {
    public void DefineMaps(IUmbracoMapper mapper) {
        mapper.Define<DonationButton, CustomElementWebhookBodyReqDonationButtonReq>((_, _) => new CustomElementWebhookBodyReqDonationButtonReq(), Map);
    }

    // Umbraco.Code.MapAll
    private void Map(DonationButton src, CustomElementWebhookBodyReqDonationButtonReq dest, MapperContext ctx) {
        dest.Id = src.Id.ToString();
        dest.Action = WebhookSyncAction.AddOrUpdate;

        dest.AddOrUpdate = new CustomElementReqDonationButtonReq();
        dest.AddOrUpdate.Name = src.Name;
        dest.AddOrUpdate.Activate = true;
        dest.AddOrUpdate.Data = GetDonationButtonReq(src);
    }

    private DonationButtonReq GetDonationButtonReq(DonationButton src) {
        var formState = new DonationFormStateReq();
        formState.CartItem = GetCartItemReq(src);
        formState.LockedParameters = [DonationFormParameter.GiftType];

        var req = new DonationButtonReq();
        req.Text = src.Text;
        req.Action = DonationButtonAction.OpenDonationForm;
        req.FormState = formState;

        return req;
    }

    private CartItemWithOptionalValueReq GetCartItemReq(DonationButton src) {
        var cartItem = new CartItemWithOptionalValueReq();
        cartItem.SetAllocation(src.Allocation, isNewGiving: false);

        return cartItem;
    }
}
