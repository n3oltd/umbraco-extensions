using N3O.Umbraco.Extensions;
using System;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Options;

public class ProjectsOptions {
    public const string SectionName = "N3O:Projects";

    public string ButtonText { get; set; }
    public string CodeFieldAlias { get; set; }
    public bool ManageProjects { get; set; }
    public TimeSpan? ReserveFor { get; set; }
    public string Source { get; set; }

    public static void EnsureConfigured(string name, string value) {
        if (!value.HasValue()) {
            throw new Exception($"{SectionName}:{name} is not configured");
        }
    }
}
