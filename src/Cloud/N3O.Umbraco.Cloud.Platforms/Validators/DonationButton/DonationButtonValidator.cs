using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public abstract class DonationButtonValidator<TItem> : ContentValidator
    where TItem : ILookup, IHoldFundDimensionOptions {
    private static readonly string Dimension1Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension1);

    private static readonly string Dimension2Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension2);

    private static readonly string Dimension3Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension3);

    private static readonly string Dimension4Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension4);

    private static readonly string PriceAlias = AliasHelper<DonationButtonContent>.PropertyAlias(x => x.Price);

    private readonly IDonationButtonAllocationAccessor _allocationAccessor;
    private readonly IFundStructureAccessor _fundStructureAccessor;
    private readonly ILookups _lookups;

    protected DonationButtonValidator(IContentHelper contentHelper,
                                      IDonationButtonAllocationAccessor allocationAccessor,
                                      IFundStructureAccessor fundStructureAccessor,
                                      ILookups lookups)
        : base(contentHelper) {
        _allocationAccessor = allocationAccessor;
        _fundStructureAccessor = fundStructureAccessor;
        _lookups = lookups;
    }

    public override bool IsValidator(ContentProperties content) {
        return content.IsComposedOf(PlatformsConstants.DonationButtons.CompositionAlias) &&
               content.IsComposedOf(FormStateAlias);
    }

    public override void Validate(ContentProperties content) {
        var itemProperty = content.GetPropertyByAlias(ItemAlias);
        var item = itemProperty.IfNotNull(x => ContentHelper.GetLookupValue<TItem>(_lookups, x));

        if (item == null) {
            if (itemProperty?.Value.HasValue() == true) {
                ErrorResult(itemProperty, "is not available on this subscription");
            }

            return;
        }

        var contentIdCustomField = _allocationAccessor.GetContentIdCustomField(content);

        if (contentIdCustomField.HasValue()) {
            ValidateContentIdCustomField(content, itemProperty, item, contentIdCustomField);
        }

        var fundDimensions = _allocationAccessor.GetFundDimensionsAsync(content).GetAwaiter().GetResult();
        var fixedFundDimensions = _allocationAccessor.GetFixedFundDimensions(content);

        ValidateFundDimensions(content, item.FundDimensionOptions, fundDimensions, fixedFundDimensions);

        var priceProperty = content.GetPropertyByAlias(PriceAlias);
        var amount = content.GetPropertyValueByAlias<decimal?>(PriceAlias).GetValueOrDefault();

        ValidateItem(content, itemProperty, item, priceProperty, amount);
    }

    protected virtual void ValidateContentIdCustomField(ContentProperties content,
                                                        IContentProperty itemProperty,
                                                        TItem item,
                                                        string alias) {
        ErrorResult(itemProperty,
                    $"cannot take the custom field {alias.Quote()}, as only a feedback has custom fields");
    }

    protected abstract void ValidateItem(ContentProperties content,
                                         IContentProperty itemProperty,
                                         TItem item,
                                         IContentProperty priceProperty,
                                         decimal amount);

    protected void ValidatePrice(IContentProperty priceProperty, decimal amount, IHoldPricing item) {
        if (item.HasAnyLockedPrice()) {
            if (amount.IsGreaterThanZero()) {
                ErrorResult(priceProperty, "cannot be specified for an item with a locked price");
            }
        } else if (!amount.IsGreaterThanZero()) {
            ErrorResult(priceProperty, "must be specified for an item without a locked price");
        }
    }

    private void ValidateFundDimension<T>(ContentProperties content,
                                          T providedValue,
                                          string formStateAlias,
                                          IEnumerable<T> allowedValues,
                                          IFundDimension fundDimension,
                                          IEnumerable<IFundDimension> fixedFundDimensions)
        where T : FundDimensionValue<T> {
        var property = content.GetPropertyByAlias(formStateAlias);

        if (providedValue == null) {
            var formStateValue = property.IfNotNull(x => ContentHelper.GetLookupValue<T>(_lookups, x));
            var isFixed = fixedFundDimensions.OrEmpty().Any(x => x.Index == fundDimension.Index);

            if (formStateValue == null && isFixed && fundDimension.IsActive && !allowedValues.IsSingle()) {
                ErrorResult(property, $"{typeof(T).Name} should have a fixed value");
            }
        } else if (allowedValues != null && !allowedValues.Contains(providedValue)) {
            ErrorResult(property, $"{providedValue.Name} is not a permitted fund dimension value");
        }
    }

    private void ValidateFundDimensions(ContentProperties content,
                                        IFundDimensionOptions options,
                                        IFundDimensionValues fundDimensions,
                                        IEnumerable<IFundDimension> fixedFundDimensions) {
        var fundStructure = _fundStructureAccessor.GetFundStructure();

        ValidateFundDimension(content,
                              fundDimensions?.Dimension1,
                              Dimension1Alias,
                              options?.Dimension1,
                              fundStructure.Dimension1,
                              fixedFundDimensions);

        ValidateFundDimension(content,
                              fundDimensions?.Dimension2,
                              Dimension2Alias,
                              options?.Dimension2,
                              fundStructure.Dimension2,
                              fixedFundDimensions);

        ValidateFundDimension(content,
                              fundDimensions?.Dimension3,
                              Dimension3Alias,
                              options?.Dimension3,
                              fundStructure.Dimension3,
                              fixedFundDimensions);

        ValidateFundDimension(content,
                              fundDimensions?.Dimension4,
                              Dimension4Alias,
                              options?.Dimension4,
                              fundStructure.Dimension4,
                              fixedFundDimensions);
    }

    protected abstract string FormStateAlias { get; }
    protected abstract string ItemAlias { get; }
}
