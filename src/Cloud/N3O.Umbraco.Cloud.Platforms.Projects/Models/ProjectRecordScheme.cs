namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class ProjectRecordScheme : Value {
    public ProjectRecordScheme(string id, int? capacity) {
        Id = id;
        Capacity = capacity;
    }

    public string Id { get; }
    public int? Capacity { get; }
}
