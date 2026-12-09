using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using System;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class FundDonationFormStateValidator : DonationFormStateValidator<FundDonationFormStateContent> {
    private static readonly string AllowCrowdfundingAlias = AliasHelper<OfferingContent>.PropertyAlias(x => x.AllowCrowdfunding);
    private static readonly string CustomFormStateAlias = AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.CustomFormState);
    private static readonly string LockedParametersAlias = AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.LockedParameters);
    private static readonly string OneTimeSuggestedAmountsAlias = AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.OneTimeSuggestedAmounts);
    private static readonly string RecurringSuggestedAmountsAlias = AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.RecurringSuggestedAmounts);
    private static readonly string SuggestedGiftTypeAlias = AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.SuggestedGiftType);

    private readonly IFundStructureAccessor _fundStructureAccessor;
    private readonly ILookups _lookups;

    public FundDonationFormStateValidator(IContentHelper contentHelper,
                                          ILookups lookups,
                                          IFundStructureAccessor fundStructureAccessor)
        : base(contentHelper, lookups) {
        _fundStructureAccessor = fundStructureAccessor;
        _lookups = lookups;
    }

    public override void Validate(ContentProperties content) {
        base.Validate(content);

        var donationItem = GetDonationItem(content);

        if (donationItem != null) {
            ValidateSuggestedAmount(content, donationItem, GivingTypes.Donation, OneTimeSuggestedAmountsAlias);
            ValidateSuggestedAmount(content, donationItem, GivingTypes.RegularGiving, RecurringSuggestedAmountsAlias);
        }

        ValidateLockedParameters(content, donationItem);
    }

    protected override IFundDimensionOptions GetFundDimensionOptions(ContentProperties content) {
        return GetDonationItem(content)?.FundDimensionOptions;
    }

    private DonationItem GetDonationItem(ContentProperties content) {
        return content.GetPropertyByAlias(AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.DonationItem))
                      .IfNotNull(x => ContentHelper.GetLookupValue<DonationItem>(_lookups, x));
    }

    private void ValidateAmountLock(IContentProperty property, DonationItem donationItem) {
        if (donationItem != null && !donationItem.HasLockedPrice()) {
            ErrorResult(property,
                        $"can only include {DonationFormParameters.Amount.Name} when {donationItem.Name} " +
                        "has a locked price");
        }
    }

    private void ValidateFundDimensionLock<T>(ContentProperties content,
                                              IContentProperty property,
                                              IReadOnlyList<DonationFormParameter> lockedParameters,
                                              DonationFormParameter parameter,
                                              IFundDimension fundDimension,
                                              IFundDimensionOptions fundDimensionOptions,
                                              Func<IFundDimensionOptions, IEnumerable<T>> getAllowedValues,
                                              string propertyAlias)
        where T : FundDimensionValue<T> {
        var isLocked = lockedParameters.Contains(parameter);

        if (isLocked && !fundDimension.IsActive) {
            ErrorResult(property, $"cannot include {parameter.Name} as that fund dimension is not in use");
        } else if (fundDimensionOptions != null) {
            HasFixedDimension(content, getAllowedValues(fundDimensionOptions), propertyAlias, isLocked);
        }
    }

    private void ValidateFundDimensionLocks(ContentProperties content,
                                            IContentProperty property,
                                            IReadOnlyList<DonationFormParameter> lockedParameters,
                                            DonationItem donationItem) {
        var fundDimensionOptions = donationItem?.FundDimensionOptions;
        var fundStructure = _fundStructureAccessor.GetFundStructure();

        ValidateFundDimensionLock(content,
                                  property,
                                  lockedParameters,
                                  DonationFormParameters.FundDimension1,
                                  fundStructure.Dimension1,
                                  fundDimensionOptions,
                                  x => x.Dimension1,
                                  AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension1));
        ValidateFundDimensionLock(content,
                                  property,
                                  lockedParameters,
                                  DonationFormParameters.FundDimension2,
                                  fundStructure.Dimension2,
                                  fundDimensionOptions,
                                  x => x.Dimension2,
                                  AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension2));
        ValidateFundDimensionLock(content,
                                  property,
                                  lockedParameters,
                                  DonationFormParameters.FundDimension3,
                                  fundStructure.Dimension3,
                                  fundDimensionOptions,
                                  x => x.Dimension3,
                                  AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension3));
        ValidateFundDimensionLock(content,
                                  property,
                                  lockedParameters,
                                  DonationFormParameters.FundDimension4,
                                  fundStructure.Dimension4,
                                  fundDimensionOptions,
                                  x => x.Dimension4,
                                  AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension4));
    }

    private void ValidateGiftTypeLock(ContentProperties content, IContentProperty property, DonationItem donationItem) {
        var suggestedGiftTypeProperty = content.GetPropertyByAlias(SuggestedGiftTypeAlias);
        var giftType = suggestedGiftTypeProperty.IfNotNull(x => ContentHelper.GetDataListValue<GiftType>(x)) ??
                       GiftTypes.OneTime;

        if (donationItem != null &&
            !donationItem.AllowedGivingTypes.OrEmpty().Select(x => x.ToGiftType()).Contains(giftType)) {
            ErrorResult(suggestedGiftTypeProperty ?? property,
                        $"must be a gift type {donationItem.Name} allows when the gift type is locked");
        }

        if (giftType == GiftTypes.Recurring && content.GetPropertyValueByAlias<int?>(AllowCrowdfundingAlias) == 1) {
            ErrorResult(content.GetPropertyByAlias(AllowCrowdfundingAlias),
                        "cannot be allowed when the gift type is locked to Recurring");
        }
    }

    private void ValidateLockedParameters(ContentProperties content, DonationItem donationItem) {
        var property = content.GetPropertyByAlias(LockedParametersAlias);
        var lockedParameters = property.IfNotNull(x => ContentHelper.GetDataListValues<DonationFormParameter>(x));

        if (!lockedParameters.HasAny()) {
            return;
        }

        if (!content.IsComposedOf(PlatformsConstants.Offerings.CompositionAlias)) {
            ErrorResult(property, "can only be set on a fund offering");
        }

        var customFormState = content.GetPropertyByAlias(CustomFormStateAlias).IfNotNull(x => x.Value?.ToString());

        if (customFormState.HasValue()) {
            ErrorResult(property, "cannot be set together with a custom form state");
        }

        if (lockedParameters.Contains(DonationFormParameters.Amount)) {
            ValidateAmountLock(property, donationItem);
        }

        if (lockedParameters.Contains(DonationFormParameters.GiftType)) {
            ValidateGiftTypeLock(content, property, donationItem);
        }

        ValidateFundDimensionLocks(content, property, lockedParameters, donationItem);
    }

    private void ValidateSuggestedAmount(ContentProperties content,
                                         DonationItem donationItem,
                                         GivingType givingType,
                                         string propertyAlias) {
        var property = content.ElementsProperties.SingleOrDefault(x => x.Alias.EqualsInvariant(propertyAlias));
        var suggestedAmounts = property.IfNotNull(x => ContentHelper.GetBlockList(x))
                                       .OrEmpty()
                                       .Select(x => x.Content)
                                       .As<DonationFormStateSuggestedAmountElement>()
                                       .ToList();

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
