using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class FundDonationFormStateValidator : DonationFormStateValidator<FundDonationFormStateContent> {
    private static readonly string CustomFormStateAlias = AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.CustomFormState);
    private static readonly string FixedGiftTypeAlias = AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.FixedGiftType);
    private static readonly string OneTimeSuggestedAmountsAlias = AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.OneTimeSuggestedAmounts);
    private static readonly string RecurringSuggestedAmountsAlias = AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.RecurringSuggestedAmounts);
    private static readonly string SuggestedGiftTypeAlias = AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.SuggestedGiftType);

    private readonly ILookups _lookups;

    public FundDonationFormStateValidator(IContentHelper contentHelper, ILookups lookups)
        : base(contentHelper, lookups) {
        _lookups = lookups;
    }

    public override void Validate(ContentProperties content) {
        base.Validate(content);

        var donationItem = GetDonationItem(content);

        if (donationItem != null) {
            ValidateSuggestedAmount(content, donationItem, GivingTypes.Donation, OneTimeSuggestedAmountsAlias);
            ValidateSuggestedAmount(content, donationItem, GivingTypes.RegularGiving, RecurringSuggestedAmountsAlias);
        }

        ValidateFixedGiftType(content, donationItem);
    }

    protected override IFundDimensionOptions GetFundDimensionOptions(ContentProperties content) {
        return GetDonationItem(content)?.FundDimensionOptions;
    }

    private DonationItem GetDonationItem(ContentProperties content) {
        return content.GetPropertyByAlias(AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.DonationItem))
                      .IfNotNull(x => ContentHelper.GetLookupValue<DonationItem>(_lookups, x));
    }

    private ElementsProperty GetSuggestedAmountsProperty(ContentProperties content, string propertyAlias) {
        return content.ElementsProperties.SingleOrDefault(x => x.Alias.EqualsInvariant(propertyAlias));
    }

    private IReadOnlyList<DonationFormStateSuggestedAmountElement> GetSuggestedAmounts(ElementsProperty property) {
        return property.IfNotNull(x => ContentHelper.GetBlockList(x))
                       .OrEmpty()
                       .Select(x => x.Content)
                       .As<DonationFormStateSuggestedAmountElement>()
                       .ToList();
    }

    private void ValidateFixedGiftType(ContentProperties content, DonationItem donationItem) {
        var property = content.GetPropertyByAlias(FixedGiftTypeAlias);
        var fixedGiftType = property.IfNotNull(x => ContentHelper.GetDataListValue<GiftType>(x));

        if (fixedGiftType == null) {
            return;
        }

        if (!content.IsComposedOf(PlatformsConstants.Offerings.CompositionAlias)) {
            ErrorResult(property, "can only be set on a fund offering");
        }

        var customFormState = content.GetPropertyByAlias(CustomFormStateAlias).IfNotNull(x => x.Value?.ToString());

        if (customFormState.HasValue()) {
            ErrorResult(property, "cannot be set together with a custom form state");
        }

        if (donationItem != null &&
            !donationItem.AllowedGivingTypes.OrEmpty().Select(x => x.ToGiftType()).Contains(fixedGiftType)) {
            ErrorResult(property, $"{fixedGiftType.Name} is not a gift type {donationItem.Name} allows");
        }

        var suggestedGiftTypeProperty = content.GetPropertyByAlias(SuggestedGiftTypeAlias);
        var suggestedGiftType = suggestedGiftTypeProperty.IfNotNull(x => ContentHelper.GetDataListValue<GiftType>(x));

        if (suggestedGiftType != null && suggestedGiftType != fixedGiftType) {
            ErrorResult(suggestedGiftTypeProperty, $"must be {fixedGiftType.Name}, the fixed gift type");
        }

        var excludedAlias = fixedGiftType == GiftTypes.OneTime
                                ? RecurringSuggestedAmountsAlias
                                : OneTimeSuggestedAmountsAlias;
        var excludedProperty = GetSuggestedAmountsProperty(content, excludedAlias);

        if (GetSuggestedAmounts(excludedProperty).HasAny()) {
            ErrorResult(excludedProperty, $"are not permitted because the gift type is fixed to {fixedGiftType.Name}");
        }
    }

    private void ValidateSuggestedAmount(ContentProperties content,
                                         DonationItem donationItem,
                                         GivingType givingType,
                                         string propertyAlias) {
        var property = GetSuggestedAmountsProperty(content, propertyAlias);
        var suggestedAmounts = GetSuggestedAmounts(property);

        if (suggestedAmounts.HasAny()) {
            if (donationItem.Pricing?.Price?.Locked == true) {
                ErrorResult(property, $"{donationItem.Name} has pricing so does not allow price handles");
            }

            if (!donationItem.AllowedGivingTypes.OrEmpty().Contains(givingType)) {
                ErrorResult(property, $"{donationItem.Name} does not allow {givingType.Name.Quote()} so these price handles are not permitted");
            }
        }
    }
}
