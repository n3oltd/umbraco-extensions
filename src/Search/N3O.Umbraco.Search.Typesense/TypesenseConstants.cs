namespace N3O.Umbraco.Search.Typesense;

public static class TypesenseConstants {
    public const string BackOfficeApiName = "TypesenseDevTools";

    public static class Fields {
        public const string CollectionIds = "collection_ids";
        public const string SearchableTagKeys = "searchable_tag_keys";
        public const string SearchableTags = "searchable_tags";
    }

    public static class Configuration {
        public static readonly string Indexing = nameof(Indexing);
        public static readonly string Section = "Typesense";
    }
    
    public static class MetadataKeys {
        public static readonly string Version = nameof(Version);
    }
}
