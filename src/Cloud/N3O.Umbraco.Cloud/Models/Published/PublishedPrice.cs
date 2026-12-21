using N3O.Umbraco.Giving.Allocations.Models;

namespace N3O.Umbraco.Cloud.Models;

public class PublishedPrice {
    public decimal Amount { get; set; }

    public Price GetPrice(bool locked) {
        return new Price(Amount, locked);
    }
}
