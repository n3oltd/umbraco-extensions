using Microsoft.Extensions.DependencyInjection;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class PlatformsProjectsComposer : Composer {
    public override void Compose(IUmbracoBuilder builder) {
        var section = builder.Config.GetSection(PlatformsProjectsConstants.Configuration.ProjectsSection);

        builder.Services.Configure<ProjectsOptions>(section);

        builder.Services.AddTransient<IProjectRecords, ProjectRecords>();
    }
}
