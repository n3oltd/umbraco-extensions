using N3O.Umbraco.Content;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Content;

public class ProjectContent : UmbracoContent<ProjectContent> {
    public string Code => GetValue(x => x.Code);
    public decimal Price => GetValue(x => x.Price);
}
