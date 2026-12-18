using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Lookups;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class FundDonationButtonValidator : DonationButtonValidator<DonationItem> {
    private static readonly string SuggestedGiftTypeAlias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.SuggestedGiftType);

    public FundDonationButtonValidator(IContentHelper contentHelper,
                                       IDonationButtonAllocationAccessor allocationAccessor,
                                       IFundStructureAccessor fundStructureAccessor,
                                       ILookups lookups)
        : base(contentHelper, allocationAccessor, fundStructureAccessor, lookups) { }

    protected override void ValidateItem(ContentProperties content,
                                         IContentProperty itemProperty,
                                         DonationItem item,
                                         IContentProperty priceProperty,
                                         decimal amount) {
        var giftType = content.GetPropertyByAlias(SuggestedGiftTypeAlias)
                              .IfNotNull(x => ContentHelper.GetDataListValue<GiftType>(x)) ?? GiftTypes.OneTime;

        if (!item.AllowedGivingTypes.OrEmpty().Select(x => x.ToGiftType()).Contains(giftType)) {
            ErrorResult(itemProperty, $"does not allow a {giftType.Name.ToLowerInvariant()} gift");
        }

        ValidatePrice(priceProperty, amount, item);
    }

    protected override string FormStateAlias => PlatformsConstants.DonationFormState.Fund;
    protected override string ItemAlias => AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.DonationItem);
}
