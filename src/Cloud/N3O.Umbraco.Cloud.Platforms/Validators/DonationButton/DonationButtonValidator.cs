using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Data;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using System;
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

    private readonly Lazy<IExternalValues> _externalValues;
    private readonly IFundStructureAccessor _fundStructureAccessor;
    private readonly ILookups _lookups;
    private readonly IOptions<DonationButtonOptions> _options;
    private readonly Lazy<IPriceCalculator> _priceCalculator;

    protected DonationButtonValidator(IContentHelper contentHelper,
                                      Lazy<IExternalValues> externalValues,
                                      IFundStructureAccessor fundStructureAccessor,
                                      ILookups lookups,
                                      IOptions<DonationButtonOptions> options,
                                      Lazy<IPriceCalculator> priceCalculator)
        : base(contentHelper) {
        _externalValues = externalValues;
        _fundStructureAccessor = fundStructureAccessor;
        _lookups = lookups;
        _options = options;
        _priceCalculator = priceCalculator;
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

        var sources = _options.Value.GetSources(content.ContentTypeAlias);

        if (sources?.ContentIdCustomField.HasValue() == true) {
            ValidateContentIdCustomField(content, itemProperty, item, sources.ContentIdCustomField);
        }

        var fundDimensions = ValidateFundDimensions(content, item.FundDimensionOptions, sources);
        var priceProperty = content.GetPropertyByAlias(PriceAlias);
        var amount = content.GetPropertyValueByAlias<decimal?>(PriceAlias).GetValueOrDefault();

        ValidateItem(content, itemProperty, item, priceProperty, amount, fundDimensions);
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
                                         decimal amount,
                                         IFundDimensionValues fundDimensions);

    protected void ValidatePrice(IContentProperty priceProperty,
                                 decimal amount,
                                 IHoldPricing item,
                                 IFundDimensionValues fundDimensions) {
        var price = _priceCalculator.Value.InBaseCurrency(item.Pricing, fundDimensions);

        if (price?.Locked == true) {
            if (amount.IsGreaterThanZero()) {
                ErrorResult(priceProperty, "cannot be specified for an item with a locked price");
            }
        } else if (!amount.IsGreaterThanZero()) {
            ErrorResult(priceProperty, "must be specified for an item without a locked price");
        }
    }

    private T ValidateFundDimension<T>(ContentProperties content,
                                       string sourceAlias,
                                       string formStateAlias,
                                       IEnumerable<T> allowedValues,
                                       bool isActive)
        where T : FundDimensionValue<T> {
        var formStateValue = content.GetPropertyByAlias(formStateAlias)
                                    .IfNotNull(x => ContentHelper.GetLookupValue<T>(_lookups, x));
        var fixedValue = formStateValue ?? (allowedValues.IsSingle() ? allowedValues.Single() : null);

        if (!sourceAlias.HasValue()) {
            return fixedValue;
        }

        var property = content.GetPropertyByAlias(sourceAlias);
        var value = _externalValues.Value.GetAsync<string>(content, sourceAlias).GetAwaiter().GetResult();

        if (!value.HasValue()) {
            if (formStateValue == null && isActive && !allowedValues.IsSingle()) {
                ErrorResult(property, $"{typeof(T).Name} should have a fixed value");
            }

            return fixedValue;
        }

        var fundDimension = _lookups.FindByName<T>(value).SingleOrDefault();

        if (fundDimension == null || (allowedValues != null && !allowedValues.Contains(fundDimension))) {
            ErrorResult(property, $"{value} is not a permitted fund dimension value");
        }

        return fundDimension;
    }

    private IFundDimensionValues ValidateFundDimensions(ContentProperties content,
                                                        IFundDimensionOptions options,
                                                        DonationButtonSources sources) {
        var fundStructure = _fundStructureAccessor.GetFundStructure();

        var dimension1 = ValidateFundDimension(content,
                                               sources?.FundDimension1,
                                               Dimension1Alias,
                                               options?.Dimension1,
                                               fundStructure.Dimension1.IsActive);

        var dimension2 = ValidateFundDimension(content,
                                               sources?.FundDimension2,
                                               Dimension2Alias,
                                               options?.Dimension2,
                                               fundStructure.Dimension2.IsActive);

        var dimension3 = ValidateFundDimension(content,
                                               sources?.FundDimension3,
                                               Dimension3Alias,
                                               options?.Dimension3,
                                               fundStructure.Dimension3.IsActive);

        var dimension4 = ValidateFundDimension(content,
                                               sources?.FundDimension4,
                                               Dimension4Alias,
                                               options?.Dimension4,
                                               fundStructure.Dimension4.IsActive);

        return new FundDimensionValues(dimension1, dimension2, dimension3, dimension4);
    }

    protected abstract string FormStateAlias { get; }
    protected abstract string ItemAlias { get; }
}
