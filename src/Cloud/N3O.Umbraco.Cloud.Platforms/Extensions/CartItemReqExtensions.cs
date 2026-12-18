using N3O.Umbraco.Cloud.Platforms.Clients;

namespace N3O.Umbraco.Cloud.Platforms.Extensions;

public static class CartItemReqExtensions {
    public static void SetAllocation(this CartItemWithOptionalValueReq cartItem,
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
}
