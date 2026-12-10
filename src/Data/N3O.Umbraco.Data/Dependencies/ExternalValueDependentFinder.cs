using N3O.Umbraco.Content;
using N3O.Umbraco.Data.DataTypes;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Data.Lookups;
using N3O.Umbraco.Dependencies;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Data.Dependencies;

public class ExternalValueDependentFinder : IDependentFinder {
    private readonly IContentCache _contentCache;
    private readonly IContentTypeService _contentTypeService;
    private readonly IDataTypeService _dataTypeService;

    public ExternalValueDependentFinder(IContentCache contentCache,
                                        IContentTypeService contentTypeService,
                                        IDataTypeService dataTypeService) {
        _contentCache = contentCache;
        _contentTypeService = contentTypeService;
        _dataTypeService = dataTypeService;
    }

    public bool CanFind(DependencyReference reference) {
        return reference.Kind == ExternalRecordDependencyKinds.ExternalRecord;
    }

    public async Task<IReadOnlyList<DependencyReference>> FindAsync(DependencyReference reference,
                                                                     CancellationToken cancellationToken) {
        var (source, key) = ExternalRecord.ParseDependencyReference(reference);
        var keyAliases = await GetKeyAliasesAsync(source);
        var dependents = new List<DependencyReference>();

        foreach (var contentType in _contentTypeService.GetAll()) {
            var contentTypeKeyAliases = contentType.CompositionPropertyTypes
                                                   .Where(x => keyAliases.ContainsKey(x.DataTypeKey))
                                                   .Select(x => keyAliases[x.DataTypeKey])
                                                   .Distinct()
                                                   .ToList();

            if (contentTypeKeyAliases.Count == 0) {
                continue;
            }

            foreach (var content in _contentCache.All(contentType.Alias)) {
                if (contentTypeKeyAliases.Any(x => HasKey(content, x, key))) {
                    dependents.Add(new DependencyReference(ContentDependencyKinds.Document, content.Key.ToString()));
                }
            }
        }

        return dependents;
    }

    private async Task<IReadOnlyDictionary<Guid, string>> GetKeyAliasesAsync(string source) {
        var dataTypes = await _dataTypeService.GetByEditorAliasAsync(DataConstants.PropertyEditorAliases.ExternalValue);
        var keyAliases = new Dictionary<Guid, string>();

        foreach (var dataType in dataTypes) {
            var configuration = dataType.ConfigurationAs<ExternalValueConfiguration>();

            if (configuration.Source == source) {
                keyAliases[dataType.Key] = configuration.KeyAlias;
            }
        }

        return keyAliases;
    }

    private bool HasKey(IPublishedContent content, string keyAlias, string key) {
        var keyProperty = content.GetProperty(keyAlias);

        if (keyProperty == null) {
            throw new Exception($"{keyAlias} is not a property of {content.ContentType.Alias}");
        }

        if (keyProperty.PropertyType.VariesByCulture()) {
            return content.Cultures.Keys.Any(x => keyProperty.GetValue(x)?.ToString() == key);
        } else {
            return keyProperty.GetValue()?.ToString() == key;
        }
    }
}
