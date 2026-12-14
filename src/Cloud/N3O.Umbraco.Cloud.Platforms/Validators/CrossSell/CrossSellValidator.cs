using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public abstract class CrossSellValidator : ContentValidator {
    private static readonly string AmountAlias = AliasHelper<CrossSellContent>.PropertyAlias(x => x.Amount);
    private static readonly string Dimension1Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension1);
    private static readonly string Dimension2Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension2);
    private static readonly string Dimension3Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension3);
    private static readonly string Dimension4Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension4);
    private static readonly string MaximumAlias = AliasHelper<CrossSellContent>.PropertyAlias(x => x.Maximum);
    private static readonly string MinimumAlias = AliasHelper<CrossSellContent>.PropertyAlias(x => x.Minimum);
    private static readonly string PercentageAlias = AliasHelper<CrossSellContent>.PropertyAlias(x => x.Percentage);
    private static readonly string StageAlias = AliasHelper<CrossSellContent>.PropertyAlias(x => x.Stage);
    private static readonly string TargetThresholdAlias = AliasHelper<CrossSellContent>.PropertyAlias(x => x.TargetThreshold);

    private readonly ILookups _lookups;
    private readonly IFundStructureAccessor _fundStructureAccessor;

    protected CrossSellValidator(IContentHelper contentHelper,
                                 ILookups lookups,
                                 IFundStructureAccessor fundStructureAccessor)
        : base(contentHelper) {
        _lookups = lookups;
        _fundStructureAccessor = fundStructureAccessor;
    }

    public override bool IsValidator(ContentProperties content) {
        return content.ContentTypeAlias == ContentTypeAlias;
    }

    public override void Validate(ContentProperties content) {
       ValidateFundDimensions(content);
       ValidateValue(content);
    }

    protected abstract IFundDimensionOptions GetFundDimensionOptions(ContentProperties content);
    protected abstract bool HasAnyLockedPrice(ContentProperties content);
    protected abstract bool HasLockedPrice(ContentProperties content, IFundDimensionValues fundDimensionValues);
    protected abstract string ContentTypeAlias { get; }

    private void ValidateFundDimensions(ContentProperties content) {
        var fundDimensionOptions = GetFundDimensionOptions(content);

        if (fundDimensionOptions != null) {
            ValidateFixedDimension(content, fundDimensionOptions);
        }
    }
    
    private void ValidateFixedDimension(ContentProperties content, IFundDimensionOptions fundDimensionOptions) {
        var fundStructure = _fundStructureAccessor.GetFundStructure();
            
        HasFixedDimension(content, fundDimensionOptions.Dimension1, Dimension1Alias, fundStructure.Dimension1.IsActive);
        HasFixedDimension(content, fundDimensionOptions.Dimension2, Dimension2Alias, fundStructure.Dimension2.IsActive);
        HasFixedDimension(content, fundDimensionOptions.Dimension3, Dimension3Alias, fundStructure.Dimension3.IsActive);
        HasFixedDimension(content, fundDimensionOptions.Dimension4, Dimension4Alias, fundStructure.Dimension4.IsActive);
    }
    
    private void ValidateValue(ContentProperties content) {
        var amount = content.GetPropertyValueByAlias<decimal?>(AmountAlias).GetValueOrDefault();
        var maximum = content.GetPropertyValueByAlias<decimal?>(MaximumAlias).GetValueOrDefault();
        var minimum = content.GetPropertyValueByAlias<decimal?>(MinimumAlias).GetValueOrDefault();
        var percentage = content.GetPropertyValueByAlias<decimal?>(PercentageAlias).GetValueOrDefault();
        var threshold = content.GetPropertyValueByAlias<decimal?>(TargetThresholdAlias).GetValueOrDefault();
        var stageProperty = content.GetPropertyByAlias(StageAlias);
        var stage = ContentHelper.GetDataListValue<ECommerceStage>(stageProperty);
        var hasAmount = amount.IsGreaterThanZero();
        var hasRelativeValue = maximum.IsGreaterThanZero() ||
                               minimum.IsGreaterThanZero() ||
                               percentage.IsGreaterThanZero();

        if (ContentTypeAlias == PlatformsConstants.CrossSells.Sponsorship && (hasAmount || hasRelativeValue)) {
            ErrorResult("Sponsorship item cannot have an amount or relative value");
        }

        if (hasAmount && HasLockedPrice(content, GetFundDimensionValues(content))) {
            ErrorResult(content.GetPropertyByAlias(AmountAlias),
                        "cannot be specified for an item with a locked price");
        }

        if (hasRelativeValue && HasAnyLockedPrice(content)) {
            ErrorResult(content.GetPropertyByAlias(PercentageAlias),
                        "cannot be specified for an item with a locked price");
        }

        if (hasRelativeValue && stage != ECommerceStages.Cart) {
            ErrorResult(stageProperty, "must be cart for a relative value");
        }

        if (threshold.IsGreaterThanZero() && stage != ECommerceStages.Cart) {
            ErrorResult(stageProperty, "must be cart for a threshold");
        }

        if (hasAmount && hasRelativeValue) {
            ErrorResult(content.GetPropertyByAlias(AmountAlias), "cannot be specified with a relative value");
        }

        if (hasRelativeValue && percentage.IsZero()) {
            ErrorResult(content.GetPropertyByAlias(PercentageAlias), "must be specified for a relative value");
        }

        if (minimum.IsGreaterThanZero() && maximum.IsGreaterThanZero() && minimum > maximum) {
            ErrorResult(content.GetPropertyByAlias(MinimumAlias), "cannot be greater than the maximum");
        }
    }

    private IFundDimensionValues GetFundDimensionValues(ContentProperties content) {
        var fundDimensionOptions = GetFundDimensionOptions(content);

        var dimension1 = GetFixedDimensionValue(content, Dimension1Alias, fundDimensionOptions?.Dimension1);
        var dimension2 = GetFixedDimensionValue(content, Dimension2Alias, fundDimensionOptions?.Dimension2);
        var dimension3 = GetFixedDimensionValue(content, Dimension3Alias, fundDimensionOptions?.Dimension3);
        var dimension4 = GetFixedDimensionValue(content, Dimension4Alias, fundDimensionOptions?.Dimension4);

        return new FundDimensionValues(dimension1, dimension2, dimension3, dimension4);
    }

    private T GetFixedDimensionValue<T>(ContentProperties content, string propertyAlias, IEnumerable<T> allowedValues)
        where T : FundDimensionValue<T> {
        var value = GetDimensionValue<T>(content, propertyAlias);

        if (value == null && allowedValues.IsSingle()) {
            value = allowedValues.Single();
        }

        return value;
    }

    private T GetDimensionValue<T>(ContentProperties content, string propertyAlias) where T : FundDimensionValue<T> {
        var property = content.GetPropertyByAlias(propertyAlias);

        return property.IfNotNull(x => ContentHelper.GetLookupValue<T>(_lookups, x));
    }

    private void HasFixedDimension<T>(ContentProperties content,
                                      IEnumerable<T> allowedValues,
                                      string propertyAlias,
                                      bool isActive)
        where T : FundDimensionValue<T> {
        var property = content.GetPropertyByAlias(propertyAlias);
        var value = GetDimensionValue<T>(content, propertyAlias);

        if (isActive && value == null && !allowedValues.IsSingle()) {
            ErrorResult(property, $"{typeof(T).Name} should have a fixed value");
        }
    }
}
