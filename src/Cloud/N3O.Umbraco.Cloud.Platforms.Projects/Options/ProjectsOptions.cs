namespace N3O.Umbraco.Cloud.Platforms.Projects.Options;

public class ProjectsOptions {
    public const string SectionName = "N3O:Projects";

    public bool ManageProjects { get; set; }
    public string Source { get; set; }
}
