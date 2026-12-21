namespace N3O.Umbraco.Cloud.Models;

public class PublishedQurbaniItem : PublishedNamedLookup {
    public PublishedFundDimensionValues FundDimensionValues { get; set; }
    public PublishedPricing Pricing { get; set; }
}