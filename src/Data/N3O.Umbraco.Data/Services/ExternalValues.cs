using Microsoft.Extensions.Logging;
using N3O.Umbraco.Data.DataTypes;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NodaTime;
using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Extensions;

namespace N3O.Umbraco.Data;

public class ExternalValues : IExternalValues {
    private readonly ConcurrentDictionary<EntityId, ExternalRecord> _records = new();
    private readonly ILogger<ExternalValues> _logger;
    private readonly IRepository<ExternalRecord> _repository;

    public ExternalValues(ILogger<ExternalValues> logger, IRepository<ExternalRecord> repository) {
        _logger = logger;
        _repository = repository;
    }

    public async Task<T> GetAsync<T>(IPublishedContent content, string alias) {
        var configuration = GetConfiguration(content, alias);
        var valueType = GetValueType(configuration.Format);

        if (!typeof(T).IsAssignableFrom(valueType) && Nullable.GetUnderlyingType(typeof(T)) != valueType) {
            throw new Exception($"{alias} holds a {valueType.Name}, not a {typeof(T).Name}");
        }

        var overrideProperty = content.GetProperty($"{alias}Override");

        object value;

        if (overrideProperty?.HasValue() == true) {
            value = ConvertOverride(overrideProperty.GetValue(), configuration.Format);
        } else {
            value = await GetRecordValueAsync(configuration, GetKey(content, configuration));
        }

        if (value == null) {
            return default;
        }

        return (T) value;
    }

    public async Task<object> GetRecordValueAsync(ExternalValueConfiguration configuration, string key) {
        var record = await GetRecordAsync(configuration, key);
        var token = (JToken) record?.Data;

        foreach (var part in (configuration.Path ?? string.Empty).Split('.')) {
            if (string.IsNullOrWhiteSpace(part) || token is not JObject obj) {
                return null;
            }

            token = obj[part];
        }

        if (token == null || token.Type == JTokenType.Null) {
            return null;
        }

        try {
            return ConvertRecordValue(token, configuration.Format);
        } catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidCastException or
                                         OverflowException or JsonException) {
            _logger.LogWarning(ex,
                               "{Source} record {Key} holds {Value} at {Path}, which is not a {Format}",
                               configuration.Source,
                               key,
                               token.ToString(Formatting.None),
                               configuration.Path,
                               configuration.Format);

            return null;
        }
    }

    public async Task<bool> IsRecordPublishedAsync(IPublishedContent content, string alias) {
        var configuration = GetConfiguration(content, alias);
        var record = await GetRecordAsync(configuration, GetKey(content, configuration));

        return record?.IsPublished == true;
    }

    private ExternalValueConfiguration GetConfiguration(IPublishedContent content, string alias) {
        var property = content.GetProperty(alias);
        var editorAlias = property?.PropertyType.EditorAlias;

        if (!editorAlias.EqualsInvariant(DataConstants.PropertyEditorAliases.ExternalValue)) {
            throw new Exception($"{alias} is not an external value property of {content.ContentType.Alias}");
        }

        return property.PropertyType.DataType.ConfigurationAs<ExternalValueConfiguration>();
    }

    private string GetKey(IPublishedContent content, ExternalValueConfiguration configuration) {
        var keyProperty = content.GetProperty(configuration.KeyAlias);

        if (keyProperty == null) {
            throw new Exception($"{configuration.KeyAlias} is not a property of {content.ContentType.Alias}");
        }

        return keyProperty.GetValue()?.ToString();
    }

    private async Task<ExternalRecord> GetRecordAsync(ExternalValueConfiguration configuration, string key) {
        if (!key.HasValue()) {
            return null;
        }

        return await GetRecordAsync(ExternalRecord.GetId(configuration.Source, key));
    }

    private Task<ExternalRecord> GetRecordAsync(EntityId id) {
        return _records.GetOrAddAtomicAsync(id, () => _repository.GetAsync(id));
    }

    private LocalDate ConvertDateOverride(object value) {
        switch (value) {
            case DateTime dateTime:
                return dateTime.ToLocalDate();

            case DateOnly dateOnly:
                return LocalDate.FromDateOnly(dateOnly);

            default:
                throw new Exception($"A {value.GetType().Name} override is not a date");
        }
    }

    private object ConvertOverride(object value, string format) {
        switch (format) {
            case DataConstants.ExternalValueFormats.Date:
                return ConvertDateOverride(value);

            case DataConstants.ExternalValueFormats.Number:
                return Convert.ToDecimal(value, CultureInfo.InvariantCulture);

            case DataConstants.ExternalValueFormats.Text:
                return value.ToString();

            default:
                throw UnrecognisedFormat(format);
        }
    }

    private object ConvertRecordValue(JToken token, string format) {
        switch (format) {
            case DataConstants.ExternalValueFormats.Date:
                return token.ToObject<DateTime>().ToLocalDate();

            case DataConstants.ExternalValueFormats.Number:
                return token.Value<decimal>();

            case DataConstants.ExternalValueFormats.Text:
                return token is JArray
                           ? token.Values<string>().Where(x => x.HasValue()).ToCsv(true)
                           : token.Value<string>();

            default:
                throw UnrecognisedFormat(format);
        }
    }

    private Type GetValueType(string format) {
        switch (format) {
            case DataConstants.ExternalValueFormats.Date:
                return typeof(LocalDate);

            case DataConstants.ExternalValueFormats.Number:
                return typeof(decimal);

            case DataConstants.ExternalValueFormats.Text:
                return typeof(string);

            default:
                throw UnrecognisedFormat(format);
        }
    }

    private Exception UnrecognisedFormat(string format) {
        return new Exception($"{format} is not an external value format");
    }
}
