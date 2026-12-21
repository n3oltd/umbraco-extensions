using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Models;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Models;

public class PublishedPricing : IPricing {
    public bool Locked { get; set; }
    public PublishedPrice Price { get; set; }
    public IEnumerable<PublishedPricingRule> Rules { get; set; }

    [JsonIgnore]
    IPrice IPricing.Price => Price.IfNotNull(x => x.GetPrice(Locked));

    [JsonIgnore]
    IEnumerable<IPricingRule> IPricing.Rules => Rules.OrEmpty().ExceptNull().Select(x => x.GetPricingRule(Locked));

    public Pricing GetPricing() {
        return new Pricing(this);
    }
}
