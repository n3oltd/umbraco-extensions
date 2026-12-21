namespace N3O.Umbraco.Data.Entities;

public partial class ExternalRecord {
    public void Unpublish() {
        IsPublished = false;
    }
}
