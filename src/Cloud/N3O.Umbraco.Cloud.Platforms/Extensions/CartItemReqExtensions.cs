using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using OurGiftType = N3O.Umbraco.Cloud.Platforms.Lookups.GiftType;

namespace N3O.Umbraco.Cloud.Platforms.Extensions;

public static class CartItemReqExtensions {
    public static void SetAllocation(this CartItemReq cartItem, AllocationIntentReq allocation, OurGiftType giftType) {
        if (giftType == GiftTypes.Recurring) {
            cartItem.Type = CartItemType.NewGiving;
            cartItem.NewGiving = new NewGivingReq();
            cartItem.NewGiving.Allocation = allocation;
        } else {
            cartItem.Type = CartItemType.NewDonation;
            cartItem.NewDonation = new NewDonationReq();
            cartItem.NewDonation.Allocation = allocation;
        }
    }
}
