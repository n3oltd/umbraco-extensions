using N3O.Umbraco.Constants;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Search.Typesense.Attributes;
using System;
using System.Collections.Generic;
using Typesense;

namespace N3O.Umbraco.Search.Typesense.Models;

public abstract class SearchDocument : Value {
    [Field("id", FieldType.String, true, true)]
    public string Id { get; set; }

    [Field("content_key", FieldType.String, true, true)]
    public Guid ContentKey { get; set; }

    [Field("culture", FieldType.String, false, true, facet: true)]
    public string Culture { get; set; }

    [Field(TypesenseConstants.Fields.SearchableTagKeys, FieldType.StringArray, false, true)]
    public IEnumerable<string> SearchableTagKeys { get; set; }

    [Field(TypesenseConstants.Fields.SearchableTags, FieldType.StringArray, false, true)]
    public IEnumerable<string> SearchableTags { get; set; }

    [Field(TypesenseConstants.Fields.Tags, FieldType.StringArray, false, true, facet: true)]
    public IEnumerable<string> Tags { get; set; }

    public static string GetId(Guid contentKey, string culture) {
        return culture.HasValue() ? $"{contentKey}_{culture}" : contentKey.ToString();
    }

    public static string GetSearchableTag(string key, string value) {
        return $"{GetSearchableTagKey(key)}{StringSeparators.Data}{value?.Trim().ToLowerInvariant()}";
    }

    public static string GetSearchableTagKey(string key) {
        return key.Trim().ToLowerInvariant();
    }

    public static string GetTag(string key, string value) {
        return $"{key.Trim()}{StringSeparators.Data}{value?.Trim()}";
    }
}
