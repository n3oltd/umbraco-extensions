using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Search.Typesense.Lookups;

public class SearchSortOption : NamedLookup {
    public SearchSortOption(string id, string name) : base(id, name) { }

    public SearchSortOption(string id, string name, string field, bool descending) : base(id, name) {
        Descending = descending;
        Field = field;
    }

    public bool Descending { get; }
    public string Field { get; }

    public string ToSortBy() => $"{Field}:{(Descending ? "desc" : "asc")}";
}
