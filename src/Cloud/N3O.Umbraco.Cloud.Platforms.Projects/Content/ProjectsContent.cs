using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Content;

public class ProjectsContent : UmbracoContent<ProjectsContent> {
    public Campaign Campaign => GetValue(x => x.Campaign);
}
