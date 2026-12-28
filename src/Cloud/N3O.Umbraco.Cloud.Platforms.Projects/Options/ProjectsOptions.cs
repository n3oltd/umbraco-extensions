namespace N3O.Umbraco.Cloud.Platforms.Projects.Options;

public class ProjectsOptions {
    public const string SectionName = "N3O:Projects";

    public string ButtonText { get; set; }
    public string CodeFieldAlias { get; set; }
    public bool ManageProjects { get; set; }
    public string Source { get; set; }
}
