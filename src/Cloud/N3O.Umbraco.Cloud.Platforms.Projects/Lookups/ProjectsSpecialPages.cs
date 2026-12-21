using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Content;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Lookups;

public class ProjectsSpecialPages : ISpecialContents {
    public static readonly SpecialContent Projects = new(AliasHelper<ProjectsPageContent>.ContentTypeAlias(),
                                                         "Projects Page",
                                                         "projectsPage",
                                                         AliasHelper<ProjectContent>.ContentTypeAlias());
}
