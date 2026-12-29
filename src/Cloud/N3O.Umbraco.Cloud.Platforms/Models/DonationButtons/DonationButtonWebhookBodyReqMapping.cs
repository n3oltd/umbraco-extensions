using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Extensions;
using NodaTime.Text;
using System.Collections.Generic;
using System.Linq;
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
        formState.LockedParameters = GetLockedParameters(src).ToList();

        var req = new DonationButtonReq();
        req.Text = src.Text;
        req.Action = DonationButtonAction.OpenDonationForm;
        req.FormState = formState;
        req.FormContent = src.FormContent;
        req.Campaign = src.Campaign?.Id;

        return req;
    }

    private CartItemWithOptionalValueReq GetCartItemReq(DonationButton src) {
        var cartItem = new CartItemWithOptionalValueReq();
        cartItem.SetAllocation(src.Allocation, isNewGiving: false);
        cartItem.ReserveFor = src.ReserveFor.IfNotNull(x => DurationPattern.JsonRoundtrip.Format(x));

        return cartItem;
    }

    private IEnumerable<DonationFormParameter> GetLockedParameters(DonationButton src) {
        var fundDimensions = src.Allocation.FundDimensions;

        if (src.Allocation.HasValue(x => x.Value)) {
            yield return DonationFormParameter.Amount;
        }

        if (fundDimensions.HasValue(x => x.Dimension1)) {
            yield return DonationFormParameter.FundDimension1;
        }

        if (fundDimensions.HasValue(x => x.Dimension2)) {
            yield return DonationFormParameter.FundDimension2;
        }

        if (fundDimensions.HasValue(x => x.Dimension3)) {
            yield return DonationFormParameter.FundDimension3;
        }

        if (fundDimensions.HasValue(x => x.Dimension4)) {
            yield return DonationFormParameter.FundDimension4;
        }

        yield return DonationFormParameter.GiftType;
    }
}
