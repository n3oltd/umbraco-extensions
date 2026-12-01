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

public abstract class DonationFormStateValidator<TDonationFormStateContent> : ContentValidator {
    private static readonly string CompositionAlias = AliasHelper<TDonationFormStateContent>.ContentTypeAlias();
    private static readonly string FixedGiftTypeAlias = AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.FixedGiftType);

    private readonly ILookups _lookups;

    protected DonationFormStateValidator(IContentHelper contentHelper, ILookups lookups)
        : base(contentHelper) {
        _lookups = lookups;
    }

    public override bool IsValidator(ContentProperties content) {
        return content.IsComposedOf(CompositionAlias);
    }

    public override void Validate(ContentProperties content) {
        var fundDimensionOptions = GetFundDimensionOptions(content);

        if (fundDimensionOptions != null) {
            ValidateDimensionAllowed(content, fundDimensionOptions);
        }

        ValidateFixedGiftType(content);
    }

    protected virtual bool CanFixGiftType(ContentProperties content) {
        return false;
    }

    protected virtual IEnumerable<GivingType> GetAllowedGivingTypes(ContentProperties content) {
        return null;
    }

    protected abstract IFundDimensionOptions GetFundDimensionOptions(ContentProperties content);

    private void ValidateDimensionAllowed(ContentProperties content, IFundDimensionOptions fundDimensionOptions) {
        DimensionAllowed(content, fundDimensionOptions.Dimension1, AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension1));
        DimensionAllowed(content, fundDimensionOptions.Dimension2, AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension2));
        DimensionAllowed(content, fundDimensionOptions.Dimension3, AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension3));
        DimensionAllowed(content, fundDimensionOptions.Dimension4, AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension4));
    }

    private void DimensionAllowed<T>(ContentProperties content,
                                     IEnumerable<T> allowedValues,
                                     string propertyAlias)
        where T : FundDimensionValue<T> {
        var property = content.GetPropertyByAlias(propertyAlias);
        var value = property.IfNotNull(x => ContentHelper.GetLookupValue<T>(_lookups, x));

        if (value != null && allowedValues != null && !allowedValues.Contains(value)) {
            ErrorResult(property, $"{value.Name} is not a permitted fund dimension value");
        }
    }

    private void ValidateFixedGiftType(ContentProperties content) {
        var property = content.GetPropertyByAlias(FixedGiftTypeAlias);
        var value = property.IfNotNull(x => ContentHelper.GetDataListValue<GiftType>(x));

        if (value == null) {
            return;
        }

        if (!CanFixGiftType(content)) {
            ErrorResult(property, "can only be set on a fund offering");
        }

        var allowedGivingTypes = GetAllowedGivingTypes(content);

        if (allowedGivingTypes != null && !allowedGivingTypes.Select(x => x.ToGiftType()).Contains(value)) {
            ErrorResult(property, $"{value.Name} is not a permitted gift type");
        }
    }

    private void HasFixedDimension<T>(ContentProperties content,
                                      IEnumerable<T> allowedValues,
                                      string propertyAlias,
                                      bool isActive)
        where T : FundDimensionValue<T> {
        var property = content.GetPropertyByAlias(propertyAlias);
        var value = property.IfNotNull(x => ContentHelper.GetLookupValue<T>(_lookups, x));

        if (isActive && value == null && !allowedValues.IsSingle()) {
            ErrorResult(property, $"{typeof(T).Name} should have a fixed value");
        }
    }
}
