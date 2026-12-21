using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Models;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;

namespace N3O.Umbraco.Cloud.Json;

public class PublishedPricingRuleJsonConverter : JsonConverter {
    private readonly ILogger<PublishedPricingRuleJsonConverter> _logger;

    public PublishedPricingRuleJsonConverter(ILogger<PublishedPricingRuleJsonConverter> logger) {
        _logger = logger;
    }

    public override bool CanConvert(Type objectType) {
        return objectType == typeof(PublishedPricingRule);
    }

    public override bool CanWrite => false;

    public override object ReadJson(JsonReader reader,
                                    Type objectType,
                                    object existingValue,
                                    JsonSerializer serializer) {
        var path = reader.Path;
        var jObject = JObject.Load(reader);
        var pricingRule = new PublishedPricingRule();

        using (var jObjectReader = jObject.CreateReader()) {
            serializer.Populate(jObjectReader, pricingRule);
        }

        var names = GetProperty(jObject, nameof(PublishedPricingRule.FundDimensions)) as JObject;

        if (!AllNamedValuesFound(names, pricingRule.FundDimensions)) {
            _logger.LogWarning("Pricing rule {Path} names an unrecognised fund dimension value in {FundDimensions}",
                               path,
                               names.ToString(Formatting.None));

            return null;
        }

        return pricingRule;
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) {
        throw new NotImplementedException();
    }

    private bool AllNamedValuesFound(JObject names, IFundDimensionValues values) {
        return NamedValueFound(names, nameof(IFundDimensionValues.Dimension1), values?.Dimension1) &&
               NamedValueFound(names, nameof(IFundDimensionValues.Dimension2), values?.Dimension2) &&
               NamedValueFound(names, nameof(IFundDimensionValues.Dimension3), values?.Dimension3) &&
               NamedValueFound(names, nameof(IFundDimensionValues.Dimension4), values?.Dimension4);
    }

    private bool NamedValueFound(JObject names, string dimension, IFundDimensionValue value) {
        var name = (string) GetProperty(names, dimension);

        return !name.HasValue() || name.EqualsInvariant(value?.Name);
    }

    private JToken GetProperty(JObject jObject, string name) {
        return jObject?.GetValue(name, StringComparison.InvariantCultureIgnoreCase);
    }
}
