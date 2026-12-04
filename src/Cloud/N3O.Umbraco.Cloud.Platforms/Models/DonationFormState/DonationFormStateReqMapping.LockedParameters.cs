using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Extensions;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Cms.Core.Mapping;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public partial class DonationFormStateReqMapping {
    private List<DonationFormParameter> GetLockedParameters(MapperContext ctx, IHoldDonationFormStateContent src) {
        if (ctx.Items.ContainsKey(WithoutLockedParametersContext)) {
            return null;
        }

        var lockedParameters = src.FormState.Fund?.LockedParameters.OrEmpty().ToList();

        if (!lockedParameters.HasAny()) {
            return null;
        }

        return lockedParameters.Select(x => x.ToEnum<DonationFormParameter>().GetValueOrThrow()).ToList();
    }

    private void SetRegularGivingWhenGiftTypeLocked(DonationFormStateReq dest) {
        if (dest.LockedParameters.OrEmpty().Contains(DonationFormParameter.GiftType) &&
            dest.CartItem?.Type == CartItemType.NewGiving) {
            dest.CartItem.NewGiving.Options = new ConnectGivingOptionsReq();
            dest.CartItem.NewGiving.Options.Type = GivingType.Regular;
        }
    }
}
