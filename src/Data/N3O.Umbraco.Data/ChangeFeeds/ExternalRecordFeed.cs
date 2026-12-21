using Microsoft.Extensions.Logging;
using N3O.Umbraco.Constants;
using N3O.Umbraco.Content;
using N3O.Umbraco.Data.DataTypes;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Data.ChangeFeeds;

public class ExternalRecordFeed : ChangeFeed<ExternalRecord> {
    private readonly IEnumerable<IContentDataChangedHandler> _contentDataChangedHandlers;
    private readonly IContentLocator _contentLocator;
    private readonly IContentTypeService _contentTypeService;

    public ExternalRecordFeed(ILogger<ExternalRecordFeed> logger,
                              IEnumerable<IContentDataChangedHandler> contentDataChangedHandlers,
                              IContentLocator contentLocator,
                              IContentTypeService contentTypeService)
        : base(logger) {
        _contentDataChangedHandlers = contentDataChangedHandlers;
        _contentLocator = contentLocator;
        _contentTypeService = contentTypeService;
    }

    protected override async Task ProcessChangeAsync(EntityChange<ExternalRecord> entityChange) {
        var sessionEntity = entityChange.SessionEntity;
        var databaseEntity = entityChange.DatabaseEntity;

        if (sessionEntity?.IsPublished != databaseEntity?.IsPublished ||
            !JToken.DeepEquals(sessionEntity?.Data, databaseEntity?.Data)) {
            var externalRecord = sessionEntity ?? databaseEntity;

            foreach (var content in GetContentShowing(externalRecord)) {
                foreach (var contentDataChangedHandler in _contentDataChangedHandlers) {
                    await contentDataChangedHandler.HandleAsync(content);
                }
            }
        }
    }

    private IReadOnlyList<IPublishedContent> GetContentShowing(ExternalRecord externalRecord) {
        var contentTypes = _contentTypeService.GetAll()
                                              .Where(x => x.CompositionPropertyTypes
                                                           .Any(y => IsExternalValue(y.PropertyEditorAlias)));

        return contentTypes.SelectMany(x => _contentLocator.AllInCulture(x.Alias, Cultures.All))
                           .Where(x => Shows(x, externalRecord))
                           .ToList();
    }

    private bool HasKey(IPublishedContent content, string keyAlias, string key) {
        var keyProperty = content.GetProperty(keyAlias);

        if (keyProperty?.PropertyType.VariesByCulture() == true) {
            return content.Cultures.Keys.Any(x => keyProperty.GetValue(x)?.ToString() == key);
        } else {
            return keyProperty?.GetValue()?.ToString() == key;
        }
    }

    private bool IsExternalValue(string editorAlias) {
        return editorAlias.EqualsInvariant(DataConstants.PropertyEditorAliases.ExternalValue);
    }

    private bool Shows(IPublishedContent content, ExternalRecord externalRecord) {
        return content.Properties
                      .Where(x => IsExternalValue(x.PropertyType.EditorAlias))
                      .Select(x => x.PropertyType.DataType.ConfigurationAs<ExternalValueConfiguration>())
                      .Any(x => x.Source == externalRecord.Source && HasKey(content, x.KeyAlias, externalRecord.Key));
    }
}
