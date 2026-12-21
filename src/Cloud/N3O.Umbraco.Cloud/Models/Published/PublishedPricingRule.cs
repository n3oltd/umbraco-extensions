using N3O.Umbraco.Giving.Allocations.Models;

namespace N3O.Umbraco.Cloud.Models;

public class PublishedPricingRule {
    public PublishedPrice Price { get; set; }
    public PublishedFundDimensionValues FundDimensions { get; set; }

    public PricingRule GetPricingRule(bool locked) {
        return new PricingRule(Price.GetPrice(locked), FundDimensions.GetFundDimensionValues());
    }
}
