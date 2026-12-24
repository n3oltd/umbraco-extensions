using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Extensions;
using System;
using System.Linq;
using System.Threading.Tasks;
using Currency = N3O.Umbraco.Financial.Currency;
using PlatformsCurrency = N3O.Umbraco.Cloud.Platforms.Clients.Currency;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public partial class DonationFormStateReqMapping {
    private decimal? GetAmount(IHoldDonationFormStateContent src) {
        if (src is CrossSellContent crossSellContent) {
            return crossSellContent.Amount;
        } else {
            return (src as OfferingContent)?.LockedAmount;
        }
    }

    private PlatformsCurrency? GetBaseCurrency() {
        return _lookups.GetAll<Currency>().Single(x => x.IsBaseCurrency).Code.ToEnum<PlatformsCurrency>();
    }

    private async Task<CartItemWithOptionalValueReq> GetCartItemReqAsync(IHoldDonationFormStateContent src) {
        var allocationIntent = await src.FormState
                                        .ToAllocationIntentWithOptionalValueReqAsync(_cdnClient,
                                                                                     includeQurbaniSeason: src is not OfferingContent);

        if (src is CrossSellContent crossSellContent) {
            allocationIntent.PlatformsContribution = GetPlatformsContributionInfoReq(crossSellContent);
        }

        var amount = GetAmount(src);

        if (amount > 0) {
            allocationIntent.Value = new MoneyReq();
            allocationIntent.Value.Currency = GetBaseCurrency();
            allocationIntent.Value.Amount = (double) amount;
        }

        var cartItem = new CartItemWithOptionalValueReq();

        SetCartItemAllocation(cartItem, allocationIntent, IsNewGiving(src));

        return cartItem;
    }

    private bool IsNewGiving(IHoldDonationFormStateContent src) {
        var campaignType = (src as OfferingContent)?.Campaign.Type;

        if (campaignType == CampaignTypes.Giving) {
            return true;
        } else if (campaignType == CampaignTypes.Qurbani) {
            return false;
        } else {
            var giftType = (src as OfferingContent)?.LockedGiftType ?? src.FormState.SuggestedGiftType;

            return giftType == GiftTypes.Recurring;
        }
    }

    private void SetCartItemAllocation(CartItemWithOptionalValueReq cartItem,
                                       AllocationIntentWithOptionalValueReq allocation,
                                       bool isNewGiving) {
        if (isNewGiving) {
            cartItem.Type = CartItemType.NewGiving;
            cartItem.NewGiving = new NewGivingWithOptionalValueReq();
            cartItem.NewGiving.Allocation = allocation;
        } else {
            cartItem.Type = CartItemType.NewDonation;
            cartItem.NewDonation = new NewDonationWithOptionalValueReq();
            cartItem.NewDonation.Allocation = allocation;
        }
    }

    private PlatformsContributionInfoReq GetPlatformsContributionInfoReq(CrossSellContent src) {
        var platformsContribution = new PlatformsContributionInfoReq();
        platformsContribution.ContributionId = Guid.NewGuid().ToString();

        src.PopulateContributionInfo(platformsContribution);

        return platformsContribution;
    }
}
