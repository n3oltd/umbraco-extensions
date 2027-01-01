using Microsoft.Extensions.DependencyInjection;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Composing;
using N3O.Umbraco.Extensions;
using Umbraco.Cms.Core.DependencyInjection;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class PlatformsProjectsComposer : Composer {
    public override void Compose(IUmbracoBuilder builder) {
        builder.Services.Configure<ProjectsOptions>(builder.Config.GetSection(ProjectsOptions.SectionName));

        builder.Services.AddOpenApiDocument(PlatformsProjectsConstants.BackOfficeApiName);
        builder.Services.AddTransient<IProjectAvailability, ProjectAvailability>();
        builder.Services.AddTransient<IProjectDonationButtons, ProjectDonationButtons>();
        builder.Services.AddTransient<IProjectRecords, ProjectRecords>();
    }
}
