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
    private static readonly string Dimension1Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension1);

    private static readonly string Dimension2Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension2);

    private static readonly string Dimension3Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension3);

    private static readonly string Dimension4Alias =
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension4);

    private static readonly string DonationItemAlias =
        AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.DonationItem);

    private static readonly string FeedbackSchemeAlias =
        AliasHelper<FeedbackDonationFormStateContent>.PropertyAlias(x => x.Scheme);

    private static readonly string PriceAlias = AliasHelper<DonationButtonContent>.PropertyAlias(x => x.Price);

    private static readonly string SponsorshipSchemeAlias =
        AliasHelper<SponsorshipDonationFormStateContent>.PropertyAlias(x => x.Scheme);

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
        var type = GetAllocationType(content);

        if (type == null) {
            ErrorResult("A donation button must also compose the feedback, fund or sponsorship donation form state");

            return;
        }

        if (type == AllocationTypes.Qurbani) {
            ErrorResult("A donation button cannot be a Qurbani donation");

            return;
        }

        var itemProperty = content.GetPropertyByAlias(GetItemAlias(type));
        var item = GetItem(itemProperty, type);

        if (item == null) {
            if (itemProperty?.Value.HasValue() == true) {
                ErrorResult(itemProperty, "is not available on this subscription");
            }

            return;
        }

        var sources = _options.Value.GetSources(content.ContentTypeAlias);

        ValidateContentIdCustomField(content, type, itemProperty, item, sources);

        var fundDimensions = ValidateFundDimensions(content, item.FundDimensionOptions, sources);

        ValidatePrice(content, type, item, fundDimensions);
    }

    private AllocationType GetAllocationType(ContentProperties content) {
        if (content.IsComposedOf(PlatformsConstants.DonationFormState.Fund)) {
            return AllocationTypes.Fund;
        } else if (content.IsComposedOf(PlatformsConstants.DonationFormState.Feedback)) {
            return AllocationTypes.Feedback;
        } else if (content.IsComposedOf(PlatformsConstants.DonationFormState.Qurbani)) {
            return AllocationTypes.Qurbani;
        } else if (content.IsComposedOf(PlatformsConstants.DonationFormState.Sponsorship)) {
            return AllocationTypes.Sponsorship;
        } else {
            return null;
        }
    }

    private IHoldFundDimensionOptions GetItem(IContentProperty itemProperty, AllocationType type) {
        if (itemProperty == null) {
            return null;
        } else if (type == AllocationTypes.Fund) {
            return ContentHelper.GetLookupValue<DonationItem>(_lookups, itemProperty);
        } else if (type == AllocationTypes.Feedback) {
            return ContentHelper.GetLookupValue<FeedbackScheme>(_lookups, itemProperty);
        } else {
            return ContentHelper.GetLookupValue<SponsorshipScheme>(_lookups, itemProperty);
        }
    }

    private string GetItemAlias(AllocationType type) {
        if (type == AllocationTypes.Fund) {
            return DonationItemAlias;
        } else if (type == AllocationTypes.Feedback) {
            return FeedbackSchemeAlias;
        } else {
            return SponsorshipSchemeAlias;
        }
    }

    private void ValidateContentIdCustomField(ContentProperties content,
                                              AllocationType type,
                                              IContentProperty itemProperty,
                                              IHoldFundDimensionOptions item,
                                              DonationButtonSources sources) {
        var alias = sources?.ContentIdCustomField;

        if (!alias.HasValue()) {
            return;
        }

        if (type != AllocationTypes.Feedback) {
            ErrorResult(itemProperty,
                        $"cannot take the custom field {alias.Quote()}, as only a feedback has custom fields");

            return;
        }

        var scheme = (FeedbackScheme) item;
        var definition = scheme.GetFeedbackCustomFieldDefinition(alias);

        if (definition == null) {
            ErrorResult(itemProperty, $"must be a scheme with the custom field {alias.Quote()}");

            return;
        }

        var contentId = new FeedbackNewCustomFieldReq();
        contentId.Alias = alias;
        contentId.Text = content.Id.ToString();

        if (definition.Type != FeedbackCustomFieldTypes.Text || !contentId.PassesValidation(definition)) {
            ErrorResult(itemProperty,
                        $"must be a scheme whose custom field {alias.Quote()} holds the content's key as text");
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

        if (!sourceAlias.HasValue()) {
            return formStateValue;
        }

        var property = content.GetPropertyByAlias(sourceAlias);
        var value = _externalValues.Value.GetAsync<string>(content, sourceAlias).GetAwaiter().GetResult();

        if (!value.HasValue()) {
            if (formStateValue == null && isActive && !allowedValues.IsSingle()) {
                ErrorResult(property, $"{typeof(T).Name} should have a fixed value");
            }

            return formStateValue;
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

    private void ValidatePrice(ContentProperties content,
                               AllocationType type,
                               IHoldFundDimensionOptions item,
                               IFundDimensionValues fundDimensions) {
        var priceProperty = content.GetPropertyByAlias(PriceAlias);
        var amount = content.GetPropertyValueByAlias<decimal?>(PriceAlias).GetValueOrDefault();

        if (type == AllocationTypes.Sponsorship) {
            if (amount.IsGreaterThanZero()) {
                ErrorResult(priceProperty, "cannot be specified for a sponsorship");
            }

            return;
        }

        var price = _priceCalculator.Value.InBaseCurrency(((IHoldPricing) item).Pricing, fundDimensions);

        if (price?.Locked == true) {
            if (amount.IsGreaterThanZero()) {
                ErrorResult(priceProperty, "cannot be specified for an item with a locked price");
            }
        } else if (!amount.IsGreaterThanZero()) {
            ErrorResult(priceProperty, "must be specified for an item without a locked price");
        }
    }
}
