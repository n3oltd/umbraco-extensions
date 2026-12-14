using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Data;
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

public class DonationButtonValidator : ContentValidator {
    private static readonly string PriceAlias = AliasHelper<DonationButtonContent>.PropertyAlias(x => x.Price);
    private static readonly string SchemeAlias = AliasHelper<DonationButtonContent>.PropertyAlias(x => x.Scheme);

    private readonly Lazy<IExternalValues> _externalValues;
    private readonly IFundStructureAccessor _fundStructureAccessor;
    private readonly ILookups _lookups;
    private readonly IOptions<DonationButtonOptions> _options;
    private readonly Lazy<IPriceCalculator> _priceCalculator;

    public DonationButtonValidator(IContentHelper contentHelper,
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
        return content.IsComposedOf(PlatformsConstants.DonationButtons.CompositionAlias);
    }

    public override void Validate(ContentProperties content) {
        var schemeProperty = content.GetPropertyByAlias(SchemeAlias);
        var scheme = schemeProperty.IfNotNull(x => ContentHelper.GetLookupValue<FeedbackScheme>(_lookups, x));

        if (scheme == null) {
            if (schemeProperty?.Value.HasValue() == true) {
                ErrorResult(schemeProperty, "is not a scheme of this subscription");
            }

            return;
        }

        var sources = _options.Value.GetSources(content.ContentTypeAlias);

        ValidateContentIdCustomField(content, schemeProperty, scheme, sources);

        var fundDimensions = ValidateFundDimensions(content, scheme, sources);

        ValidatePrice(content, scheme, fundDimensions);
    }

    private void ValidateContentIdCustomField(ContentProperties content,
                                              IContentProperty schemeProperty,
                                              FeedbackScheme scheme,
                                              DonationButtonSources sources) {
        var alias = sources?.ContentIdCustomField;

        if (!alias.HasValue()) {
            return;
        }

        var definition = scheme.GetFeedbackCustomFieldDefinition(alias);

        if (definition == null) {
            ErrorResult(schemeProperty, $"must be a scheme with the custom field {alias.Quote()}");

            return;
        }

        var contentId = new FeedbackNewCustomFieldReq();
        contentId.Alias = alias;
        contentId.Text = content.Id.ToString();

        if (definition.Type != FeedbackCustomFieldTypes.Text || !contentId.PassesValidation(definition)) {
            ErrorResult(schemeProperty,
                        $"must be a scheme whose custom field {alias.Quote()} holds the content's key as text");
        }
    }

    private T ValidateFundDimension<T>(ContentProperties content,
                                       string sourceAlias,
                                       IEnumerable<T> allowedValues,
                                       bool isActive)
        where T : FundDimensionValue<T> {
        if (!sourceAlias.HasValue()) {
            return null;
        }

        var property = content.GetPropertyByAlias(sourceAlias);
        var value = _externalValues.Value.GetAsync<string>(content, sourceAlias).GetAwaiter().GetResult();

        if (!value.HasValue()) {
            if (isActive && !allowedValues.IsSingle()) {
                ErrorResult(property, $"{typeof(T).Name} should have a fixed value");
            }

            return null;
        }

        var fundDimension = _lookups.FindByName<T>(value).SingleOrDefault();

        if (fundDimension == null || (allowedValues != null && !allowedValues.Contains(fundDimension))) {
            ErrorResult(property, $"{value} is not a permitted fund dimension value");
        }

        return fundDimension;
    }

    private IFundDimensionValues ValidateFundDimensions(ContentProperties content,
                                                        FeedbackScheme scheme,
                                                        DonationButtonSources sources) {
        var fundStructure = _fundStructureAccessor.GetFundStructure();
        var options = scheme.FundDimensionOptions;

        var dimension1 = ValidateFundDimension(content,
                                               sources?.FundDimension1,
                                               options?.Dimension1,
                                               fundStructure.Dimension1.IsActive);

        var dimension2 = ValidateFundDimension(content,
                                               sources?.FundDimension2,
                                               options?.Dimension2,
                                               fundStructure.Dimension2.IsActive);

        var dimension3 = ValidateFundDimension(content,
                                               sources?.FundDimension3,
                                               options?.Dimension3,
                                               fundStructure.Dimension3.IsActive);

        var dimension4 = ValidateFundDimension(content,
                                               sources?.FundDimension4,
                                               options?.Dimension4,
                                               fundStructure.Dimension4.IsActive);

        return new FundDimensionValues(dimension1, dimension2, dimension3, dimension4);
    }

    private void ValidatePrice(ContentProperties content, FeedbackScheme scheme, IFundDimensionValues fundDimensions) {
        var priceProperty = content.GetPropertyByAlias(PriceAlias);
        var amount = content.GetPropertyValueByAlias<decimal?>(PriceAlias).GetValueOrDefault();
        var price = _priceCalculator.Value.InBaseCurrency(scheme.Pricing, fundDimensions);

        if (price?.Locked == true) {
            if (amount.IsGreaterThanZero()) {
                ErrorResult(priceProperty, "cannot be specified for an item with a locked price");
            }
        } else if (!amount.IsGreaterThanZero()) {
            ErrorResult(priceProperty, "must be specified for an item without a locked price");
        }
    }
}
