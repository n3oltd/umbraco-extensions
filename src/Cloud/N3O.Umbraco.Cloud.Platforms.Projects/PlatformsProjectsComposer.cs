using Microsoft.Extensions.DependencyInjection;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Composing;
using N3O.Umbraco.Content;
using N3O.Umbraco.Search.Typesense;
using Umbraco.Cms.Core.DependencyInjection;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class PlatformsProjectsComposer : Composer {
    public override void Compose(IUmbracoBuilder builder) {
        var section = builder.Config.GetSection(PlatformsProjectsConstants.Configuration.ProjectsSection);

        builder.Services.Configure<ProjectsOptions>(section);

        builder.Services.AddTransient<IProjectRecords, ProjectRecords>();
        builder.Services.AddTransient<IProjectsFinder, ProjectsFinder>();

        TypesenseHelper.RegisterCollectionFor<ProjectDocument>(AliasHelper<ProjectContent>.ContentTypeAlias());
    }
}
