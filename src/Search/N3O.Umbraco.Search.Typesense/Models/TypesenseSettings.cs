namespace N3O.Umbraco.Search.Typesense.Models;

public class TypesenseSettings {
    public string ApiKey { get; set; }
    public string IndexingUrl { get; set; }
    public string SearchApiKey { get; set; }
    public string Node { get; set; }
    public int Port { get; set; }
}