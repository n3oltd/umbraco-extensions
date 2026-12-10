using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using UdiEntityType = Umbraco.Cms.Core.Constants.UdiEntityType;

namespace N3O.Umbraco.Dependencies;

public class ReferencingDocumentDependentFinder : IDependentFinder {
    private readonly IContentService _contentService;
    private readonly DataValueReferenceFactoryCollection _dataValueReferenceFactories;
    private readonly PropertyEditorCollection _propertyEditors;
    private readonly ITrackedReferencesService _trackedReferencesService;

    public ReferencingDocumentDependentFinder(IContentService contentService,
                                              DataValueReferenceFactoryCollection dataValueReferenceFactories,
                                              PropertyEditorCollection propertyEditors,
                                              ITrackedReferencesService trackedReferencesService) {
        _contentService = contentService;
        _dataValueReferenceFactories = dataValueReferenceFactories;
        _propertyEditors = propertyEditors;
        _trackedReferencesService = trackedReferencesService;
    }

    public bool CanFind(DependencyReference reference) {
        return reference.Kind == ContentDependencyKinds.Document;
    }

    public async Task<IReadOnlyList<DependencyReference>> FindAsync(DependencyReference reference,
                                                                     CancellationToken cancellationToken) {
        var key = Guid.Parse(reference.Id);
        var udi = Udi.Create(UdiEntityType.Document, key);
        var dependents = new List<DependencyReference>();

        foreach (var referrerKey in await GetReferrerKeysAsync(key)) {
            var content = _contentService.GetById(referrerKey);

            if (content?.Published == true && !content.Trashed && PublishedValuesReference(content, udi)) {
                dependents.Add(new DependencyReference(ContentDependencyKinds.Document, referrerKey.ToString()));
            }
        }

        return dependents;
    }

    private async Task<IReadOnlyList<Guid>> GetReferrerKeysAsync(Guid key) {
        var attempt = await _trackedReferencesService.GetPagedRelationsForItemAsync(key,
                                                                                   UmbracoObjectTypes.Document,
                                                                                   0,
                                                                                   int.MaxValue,
                                                                                   false);

        if (!attempt.Success) {
            return [];
        }

        return attempt.Result
                      .Items
                      .Where(x => x.NodeType == UdiEntityType.Document)
                      .Select(x => x.NodeKey)
                      .Distinct()
                      .ToList();
    }

    private bool PublishedValuesReference(IContent content, Udi udi) {
        foreach (var property in content.Properties) {
            if (!_propertyEditors.TryGet(property.PropertyType.PropertyEditorAlias, out var dataEditor)) {
                continue;
            }

            var publishedValues = property.Values.Select(x => x.PublishedValue);
            var references = _dataValueReferenceFactories.GetReferences(dataEditor, publishedValues);

            if (references.Any(x => x.Udi == udi)) {
                return true;
            }
        }

        return false;
    }
}
