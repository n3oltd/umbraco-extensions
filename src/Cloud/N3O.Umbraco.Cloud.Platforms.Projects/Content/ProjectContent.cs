using N3O.Umbraco.Content;
using System.Collections.Generic;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Content;

public class ProjectContent : UmbracoContent<ProjectContent> {
    public string Code => GetValue(x => x.Code);
    public IEnumerable<IPublishedContent> Collection => GetPickedAs(x => x.Collection);
    public bool HidePage => GetValue(x => x.HidePage);
    public MediaWithCrops Image => GetValue(x => x.Image);
    public decimal Price => GetValue(x => x.Price);
    public string Summary => GetValue(x => x.Summary);
    public string Title => GetValue(x => x.Title);
}
