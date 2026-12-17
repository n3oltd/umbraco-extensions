using Microsoft.Extensions.Logging;
using N3O.Umbraco.Data.DataTypes;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Localization;
using NodaTime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Umbraco.Cms.Api.Management.Factories;
using Umbraco.Cms.Api.Management.ViewModels.Document;
using Umbraco.Cms.Api.Management.ViewModels.Document.Item;
using Umbraco.Cms.Api.Management.ViewModels.DocumentBlueprint.Item;
using Umbraco.Cms.Api.Management.ViewModels.DocumentType;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentPublishing;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;
using OurDataTypes = N3O.Umbraco.Data.Lookups.DataTypes;

namespace N3O.Umbraco.Data.Presentation;

public class ExternalValueDocumentPresentationFactory : IDocumentPresentationFactory {
    private readonly IDataTypeService _dataTypeService;
    private readonly IExternalValues _externalValues;
    private readonly IFormatter _formatter;
    private readonly IDocumentPresentationFactory _inner;
    private readonly ILogger<ExternalValueDocumentPresentationFactory> _logger;

    public ExternalValueDocumentPresentationFactory(IDocumentPresentationFactory inner,
                                                    IDataTypeService dataTypeService,
                                                    IExternalValues externalValues,
                                                    IFormatter formatter,
                                                    ILogger<ExternalValueDocumentPresentationFactory> logger) {
        _dataTypeService = dataTypeService;
        _externalValues = externalValues;
        _formatter = formatter;
        _inner = inner;
        _logger = logger;
    }

    public async Task<DocumentResponseModel> CreateResponseModelAsync(IContent content,
                                                                      ContentScheduleCollection schedule) {
        var response = await _inner.CreateResponseModelAsync(content, schedule);

        await AddExternalValuesAsync(content, response, published: false);

        return response;
    }

    public async Task<PublishedDocumentResponseModel> CreatePublishedResponseModelAsync(IContent content) {
        var response = await _inner.CreatePublishedResponseModelAsync(content);

        await AddExternalValuesAsync(content, response, published: true);

        return response;
    }

    public DocumentItemResponseModel CreateItemResponseModel(IDocumentEntitySlim entity) =>
        _inner.CreateItemResponseModel(entity);

    public DocumentBlueprintItemResponseModel CreateBlueprintItemResponseModel(IDocumentEntitySlim entity) =>
        _inner.CreateBlueprintItemResponseModel(entity);

    public IEnumerable<DocumentVariantItemResponseModel> CreateVariantsItemResponseModels(IDocumentEntitySlim entity) =>
        _inner.CreateVariantsItemResponseModels(entity);

    public DocumentTypeReferenceResponseModel CreateDocumentTypeReferenceResponseModel(IDocumentEntitySlim entity) =>
        _inner.CreateDocumentTypeReferenceResponseModel(entity);

    private async Task AddExternalValuesAsync(IContent content, DocumentResponseModel response, bool published) {
        var editorAlias = DataConstants.PropertyEditorAliases.ExternalValue;
        var properties = content.Properties
                                .Where(x => x.PropertyType.PropertyEditorAlias.EqualsInvariant(editorAlias))
                                .ToList();

        if (properties.Count == 0) {
            return;
        }

        var values = response.Values.Where(x => !x.EditorAlias.EqualsInvariant(editorAlias)).ToList();

        foreach (var property in properties) {
            try {
                await AddValuesAsync(content, property, published, response.Variants, values);
            } catch (Exception ex) when (ex is not OperationCanceledException) {
                LogLookupFailure(ex, content, property);
            }
        }

        response.Values = values;
    }

    private async Task AddValuesAsync(IContent content,
                                      IProperty property,
                                      bool published,
                                      IEnumerable<DocumentVariantResponseModel> variants,
                                      List<DocumentValueResponseModel> values) {
        var dataType = await _dataTypeService.GetAsync(property.PropertyType.DataTypeKey);
        var configuration = dataType.ConfigurationAs<ExternalValueConfiguration>();
        var keyProperty = content.Properties[configuration.KeyAlias];

        if (keyProperty == null) {
            var message = $"{configuration.KeyAlias} is not a property of {content.ContentType.Alias}";

            throw new InvalidOperationException(message);
        }

        var propertyType = property.PropertyType;
        var variesByCulture = propertyType.VariesByCulture();
        var variesBySegment = propertyType.VariesBySegment();
        var keyVariesByCulture = keyProperty.PropertyType.VariesByCulture();
        var keyVariesBySegment = keyProperty.PropertyType.VariesBySegment();

        if ((keyVariesByCulture && !variesByCulture) || (keyVariesBySegment && !variesBySegment)) {
            throw new InvalidOperationException($"{keyProperty.Alias} has variations missing from {property.Alias}");
        }

        var variations = variants.Select(x => (Culture: variesByCulture ? x.Culture : null,
                                               Segment: variesBySegment ? x.Segment : null))
                                 .Distinct();

        foreach (var (culture, segment) in variations) {
            var keyCulture = keyVariesByCulture ? culture : null;
            var keySegment = keyVariesBySegment ? segment : null;
            var key = keyProperty.GetValue(keyCulture, keySegment, published)?.ToString();

            try {
                var value = await _externalValues.GetRecordValueAsync(configuration, key);

                if (value == null) {
                    continue;
                }

                var entry = new DocumentValueResponseModel();
                entry.Alias = property.Alias;
                entry.Culture = culture;
                entry.Segment = segment;
                entry.EditorAlias = propertyType.PropertyEditorAlias;
                entry.Value = ToText(value);

                values.Add(entry);
            } catch (Exception ex) when (ex is not OperationCanceledException) {
                LogLookupFailure(ex, content, property);
            }
        }
    }

    private void LogLookupFailure(Exception exception, IContent content, IProperty property) {
        _logger.LogWarning(exception,
                           "Could not resolve external value {PropertyAlias} on document {DocumentKey}",
                           property.Alias,
                           content.Key);
    }

    private string ToText(object value) {
        switch (value) {
            case decimal number when number == decimal.Truncate(number) &&
                                     number >= long.MinValue && number <= long.MaxValue:
                return OurDataTypes.Integer.ToText(_formatter, (long) number);

            case decimal number:
                return OurDataTypes.Decimal.ToText(_formatter, number);

            case LocalDate date:
                return OurDataTypes.Date.ToText(_formatter, date);

            default:
                return value.ToString();
        }
    }
}
