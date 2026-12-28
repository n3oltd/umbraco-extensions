using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using System;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public partial class DonationFormStateReqMapping {
    private decimal? GetAmount(IHoldDonationFormStateContent src) {
        if (src is CrossSellContent crossSellContent) {
            return crossSellContent.Amount;
        } else {
            return (src as OfferingContent)?.LockedAmount;
        }
    }

    private async Task<CartItemWithOptionalValueReq> GetCartItemReqAsync(IHoldDonationFormStateContent src) {
        var allocationIntent = await src.FormState
                                        .ToAllocationIntentWithOptionalValueReqAsync(_cdnClient,
                                                                                     includeQurbaniSeason: src is not OfferingContent);

        if (src is CrossSellContent crossSellContent) {
            allocationIntent.PlatformsContribution = GetPlatformsContributionInfoReq(crossSellContent);
        }

        allocationIntent.SetValueInBaseCurrency(_baseCurrencyAccessor, GetAmount(src));

        var cartItem = new CartItemWithOptionalValueReq();

        cartItem.SetAllocation(allocationIntent, IsNewGiving(src));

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

    private PlatformsContributionInfoReq GetPlatformsContributionInfoReq(CrossSellContent src) {
        var platformsContribution = new PlatformsContributionInfoReq();
        platformsContribution.ContributionId = Guid.NewGuid().ToString();

        src.PopulateContributionInfo(platformsContribution);

        return platformsContribution;
    }
}
