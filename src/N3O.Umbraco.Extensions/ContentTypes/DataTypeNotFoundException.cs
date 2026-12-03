using N3O.Umbraco.Extensions;
using System;

namespace N3O.Umbraco.ContentTypes;

public class DataTypeNotFoundException : Exception {
    public DataTypeNotFoundException(string nameOrKey, string contentTypeAlias, string propertyAlias)
        : this(nameOrKey, contentTypeAlias, propertyAlias, null) { }

    public DataTypeNotFoundException(string nameOrKey,
                                     string contentTypeAlias,
                                     string propertyAlias,
                                     string resolution)
        : base(GetMessage(nameOrKey, contentTypeAlias, propertyAlias, resolution)) {
        NameOrKey = nameOrKey;
        ContentTypeAlias = contentTypeAlias;
        PropertyAlias = propertyAlias;
    }

    public string ContentTypeAlias { get; }
    public string NameOrKey { get; }
    public string PropertyAlias { get; }

    private static string GetMessage(string nameOrKey,
                                     string contentTypeAlias,
                                     string propertyAlias,
                                     string resolution) {
        var message = $"No data type found named {nameOrKey.Quote()} for property {propertyAlias.Quote()} on " +
                      $"content type {contentTypeAlias.Quote()}";

        return resolution.HasValue() ? message + ". " + resolution : message;
    }
}
