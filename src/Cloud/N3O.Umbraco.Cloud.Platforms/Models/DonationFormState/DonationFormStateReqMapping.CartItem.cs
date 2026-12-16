using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Currency = N3O.Umbraco.Financial.Currency;
using PlatformsCurrency = N3O.Umbraco.Cloud.Platforms.Clients.Currency;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public partial class DonationFormStateReqMapping {
    private async Task<CartItemReq> GetCartItemReqAsync(IHoldDonationFormStateContent src,
                                                        IReadOnlyDictionary<string, string> tags) {
        var currency = _lookups.GetAll<Currency>().Single(x => x.IsBaseCurrency).Code.ToEnum<PlatformsCurrency>();

        var cartItem = new CartItemReq();
        cartItem.Id = Guid.NewGuid().ToString();
        cartItem.Currency = currency;

        var amount = 0d;
        
        if (src is CrossSellContent crossSellContent && crossSellContent.Amount.HasValue()) {
            amount = (double) crossSellContent.Amount;
        }

        var allocationIntent = await src.FormState.ToAllocationIntentReqAsync(_cdnClient, currency, amount);
        allocationIntent.PlatformsContribution = GetPlatformsContributionInfoReq(src);

        cartItem.SetAllocation(allocationIntent, src.FormState.SuggestedGiftType);

        if (tags.HasAny()) {
            cartItem.Tags = tags.ToTagCollectionReq();
        }

        return cartItem;
    }

    private PlatformsContributionInfoReq GetPlatformsContributionInfoReq(IHoldDonationFormStateContent src) {
        var platformsContribution = new PlatformsContributionInfoReq();
        platformsContribution.ContributionId = Guid.NewGuid().ToString();

        src.PopulateContributionInfo(_cdnClient, platformsContribution);

        return platformsContribution;
    }
}
