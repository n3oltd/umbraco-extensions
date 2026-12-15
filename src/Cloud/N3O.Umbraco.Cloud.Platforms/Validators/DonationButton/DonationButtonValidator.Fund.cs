using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Cloud.Platforms.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Data;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using System;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class FundDonationButtonValidator : DonationButtonValidator<DonationItem> {
    private static readonly string SuggestedGiftTypeAlias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.SuggestedGiftType);

    public FundDonationButtonValidator(IContentHelper contentHelper,
                                       Lazy<IExternalValues> externalValues,
                                       IFundStructureAccessor fundStructureAccessor,
                                       ILookups lookups,
                                       IOptions<DonationButtonOptions> options,
                                       Lazy<IPriceCalculator> priceCalculator)
        : base(contentHelper, externalValues, fundStructureAccessor, lookups, options, priceCalculator) { }

    protected override void ValidateItem(ContentProperties content,
                                         IContentProperty itemProperty,
                                         DonationItem item,
                                         IContentProperty priceProperty,
                                         decimal amount,
                                         IFundDimensionValues fundDimensions) {
        var giftType = content.GetPropertyByAlias(SuggestedGiftTypeAlias)
                              .IfNotNull(x => ContentHelper.GetDataListValue<GiftType>(x)) ?? GiftTypes.OneTime;

        if (!item.AllowedGivingTypes.OrEmpty().Select(x => x.ToGiftType()).Contains(giftType)) {
            ErrorResult(itemProperty, $"does not allow a {giftType.Name.ToLowerInvariant()} gift");
        }

        ValidatePrice(priceProperty, amount, item, fundDimensions);
    }

    protected override string FormStateAlias => PlatformsConstants.DonationFormState.Fund;
    protected override string ItemAlias => AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.DonationItem);
}
