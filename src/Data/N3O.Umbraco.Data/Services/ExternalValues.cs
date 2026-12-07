using Microsoft.Extensions.Logging;
using N3O.Umbraco.Data.DataTypes;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NodaTime;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Extensions;

namespace N3O.Umbraco.Data;

public class ExternalValues : IExternalValues {
    private readonly Dictionary<EntityId, ExternalRecord> _records = new();
    private readonly ILogger<ExternalValues> _logger;
    private readonly IRepository<ExternalRecord> _repository;

    public ExternalValues(ILogger<ExternalValues> logger, IRepository<ExternalRecord> repository) {
        _logger = logger;
        _repository = repository;
    }

    public async Task<T> GetAsync<T>(IPublishedContent content, string alias) {
        var property = content.GetProperty(alias);
        var editorAlias = property?.PropertyType.EditorAlias;

        if (!editorAlias.EqualsInvariant(DataConstants.PropertyEditorAliases.ExternalValue)) {
            throw new Exception($"{alias} is not an external value property of {content.ContentType.Alias}");
        }

        var configuration = property.PropertyType.DataType.ConfigurationAs<ExternalValueConfiguration>();
        var valueType = GetValueType(configuration.Format);

        if (!typeof(T).IsAssignableFrom(valueType) && Nullable.GetUnderlyingType(typeof(T)) != valueType) {
            throw new Exception($"{alias} holds a {valueType.Name}, not a {typeof(T).Name}");
        }

        var overrideProperty = content.GetProperty($"{alias}Override");

        object value;

        if (overrideProperty?.HasValue() == true) {
            value = ConvertOverride(overrideProperty.GetValue(), configuration.Format);
        } else {
            var keyProperty = content.GetProperty(configuration.KeyAlias);

            if (keyProperty == null) {
                throw new Exception($"{configuration.KeyAlias} is not a property of {content.ContentType.Alias}");
            }

            value = await GetRecordValueAsync(configuration, keyProperty.GetValue()?.ToString());
        }

        if (value == null) {
            return default;
        }

        return (T) value;
    }

    public async Task<object> GetRecordValueAsync(ExternalValueConfiguration configuration, string key) {
        if (!key.HasValue()) {
            return null;
        }

        var record = await GetRecordAsync(ExternalRecord.GetId(configuration.Source, key));
        var token = record?.Data?.SelectToken(configuration.Path);

        if (token == null || token.Type == JTokenType.Null) {
            return null;
        }

        try {
            return ConvertRecordValue(token, configuration.Format);
        } catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or
                                         JsonException) {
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

    private async Task<ExternalRecord> GetRecordAsync(EntityId id) {
        if (!_records.TryGetValue(id, out var record)) {
            record = await _repository.GetAsync(id);

            _records[id] = record;
        }

        return record;
    }

    private object ConvertOverride(object value, string format) {
        switch (format) {
            case DataConstants.ExternalValueFormats.Date:
                return value switch {
                    DateTime dateTime => dateTime.ToLocalDate(),
                    DateOnly dateOnly => LocalDate.FromDateOnly(dateOnly),
                    _ => throw new Exception($"A {value.GetType().Name} override is not a date")
                };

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
                return token.Value<string>();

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
