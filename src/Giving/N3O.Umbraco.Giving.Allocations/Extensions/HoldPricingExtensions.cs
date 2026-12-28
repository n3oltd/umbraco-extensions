using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Models;
using System.Linq;

namespace N3O.Umbraco.Giving.Allocations.Extensions;

public static class HoldPricingExtensions {
    public static bool CanHaveLockedPrice(this IHoldPricing holdPricing, IFundDimensionValues fundDimensions) {
        return holdPricing.HasLockedPrice() ||
               holdPricing?.Pricing?.Rules.OrEmpty()
                                          .Any(x => x.Price?.Locked == true &&
                                                    RuleCanMatch(x.FundDimensions, fundDimensions)) == true;
    }

    public static bool HasPricing(this IHoldPricing holdPricing) {
        return holdPricing.HasValue(x => x.Pricing);
    }
    
    public static bool HasPrice(this IHoldPricing holdPricing) {
        return holdPricing.HasValue(x => x.Pricing?.Price);
    }
    
    public static bool HasAnyLockedPrice(this IHoldPricing holdPricing) {
        return holdPricing.HasLockedPrice() ||
               holdPricing?.Pricing?.Rules.OrEmpty().Any(x => x.Price?.Locked == true) == true;
    }

    public static bool HasLockedPrice(this IHoldPricing holdPricing) {
        return holdPricing?.Pricing?.Price?.Locked == true;
    }

    private static bool DimensionCanMatch<T>(T ruleValue, T ourValue) where T : FundDimensionValue<T> {
        return !ruleValue.HasValue() || !ourValue.HasValue() || ruleValue == ourValue;
    }

    private static bool RuleCanMatch(IFundDimensionValues ruleValues, IFundDimensionValues ourValues) {
        return DimensionCanMatch(ruleValues?.Dimension1, ourValues?.Dimension1) &&
               DimensionCanMatch(ruleValues?.Dimension2, ourValues?.Dimension2) &&
               DimensionCanMatch(ruleValues?.Dimension3, ourValues?.Dimension3) &&
               DimensionCanMatch(ruleValues?.Dimension4, ourValues?.Dimension4);
    }
}
