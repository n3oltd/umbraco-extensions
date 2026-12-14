using Microsoft.Extensions.Logging;
using N3O.Umbraco.Content;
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
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Data;

public class ExternalValues : IExternalValues {
    private readonly ConcurrentDictionary<EntityId, ExternalRecord> _records = new();
    private readonly IDataTypeService _dataTypeService;
    private readonly ILogger<ExternalValues> _logger;
    private readonly IRepository<ExternalRecord> _repository;

    public ExternalValues(IDataTypeService dataTypeService,
                          ILogger<ExternalValues> logger,
                          IRepository<ExternalRecord> repository) {
        _dataTypeService = dataTypeService;
        _logger = logger;
        _repository = repository;
    }

    public async Task<T> GetAsync<T>(ContentProperties content, string alias) {
        var property = content.GetPropertyByAlias(alias);

        EnsureExternalValue(property?.Type.PropertyEditorAlias, alias, content.ContentTypeAlias);

        var dataType = await _dataTypeService.GetAsync(property.Type.DataTypeKey);
        var configuration = dataType.ConfigurationAs<ExternalValueConfiguration>();
        var overrideValue = content.GetPropertyByAlias(GetOverrideAlias(alias))?.Value;

        if (overrideValue is string text && !text.HasValue()) {
            overrideValue = null;
        }

        var keyProperty = content.GetPropertyByAlias(configuration.KeyAlias);

        return await ResolveAsync<T>(alias,
                                     configuration,
                                     overrideValue,
                                     keyProperty != null,
                                     keyProperty?.Value,
                                     content.ContentTypeAlias);
    }

    public async Task<T> GetAsync<T>(IPublishedContent content, string alias) {
        var property = content.GetProperty(alias);

        EnsureExternalValue(property?.PropertyType.EditorAlias, alias, content.ContentType.Alias);

        var configuration = property.PropertyType.DataType.ConfigurationAs<ExternalValueConfiguration>();
        var overrideProperty = content.GetProperty(GetOverrideAlias(alias));
        var overrideValue = overrideProperty?.HasValue() == true ? overrideProperty.GetValue() : null;
        var keyProperty = content.GetProperty(configuration.KeyAlias);

        return await ResolveAsync<T>(alias,
                                     configuration,
                                     overrideValue,
                                     keyProperty != null,
                                     keyProperty?.GetValue(),
                                     content.ContentType.Alias);
    }

    public async Task<object> GetRecordValueAsync(ExternalValueConfiguration configuration, string key) {
        if (!key.HasValue()) {
            return null;
        }

        var record = await GetRecordAsync(ExternalRecord.GetId(configuration.Source, key));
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

    private void EnsureExternalValue(string editorAlias, string alias, string contentTypeAlias) {
        if (!editorAlias.EqualsInvariant(DataConstants.PropertyEditorAliases.ExternalValue)) {
            throw new Exception($"{alias} is not an external value property of {contentTypeAlias}");
        }
    }

    private string GetOverrideAlias(string alias) {
        return $"{alias}Override";
    }

    private async Task<T> ResolveAsync<T>(string alias,
                                          ExternalValueConfiguration configuration,
                                          object overrideValue,
                                          bool hasKeyProperty,
                                          object key,
                                          string contentTypeAlias) {
        var valueType = GetValueType(configuration.Format);

        if (!typeof(T).IsAssignableFrom(valueType) && Nullable.GetUnderlyingType(typeof(T)) != valueType) {
            throw new Exception($"{alias} holds a {valueType.Name}, not a {typeof(T).Name}");
        }

        object value;

        if (overrideValue != null) {
            value = ConvertOverride(overrideValue, configuration.Format);
        } else if (!hasKeyProperty) {
            throw new Exception($"{configuration.KeyAlias} is not a property of {contentTypeAlias}");
        } else {
            value = await GetRecordValueAsync(configuration, key?.ToString());
        }

        if (value == null) {
            return default;
        }

        return (T) value;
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
