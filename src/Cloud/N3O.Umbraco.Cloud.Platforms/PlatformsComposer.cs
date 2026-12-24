using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using N3O.Umbraco.Cloud.Platforms.Hosting;
using N3O.Umbraco.Cloud.Platforms.TagHelpers;
using N3O.Umbraco.Composing;
using N3O.Umbraco.Extensions;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Web.Common.ApplicationBuilder;

namespace N3O.Umbraco.Cloud.Platforms;

public class PlatformsComposer : Composer {
    public override void Compose(IUmbracoBuilder builder) {
        builder.Components().Append<PlatformsSchemaComponent>();

        builder.Services.AddOpenApiDocument(PlatformsConstants.BackOfficeApiName);
        builder.Services.AddOpenApiDocument(PlatformsConstants.DevToolsApiName);
        builder.Services.AddSingleton<ICampaignAccessor, CampaignAccessor>();
        builder.Services.AddSingleton<ICampaignIdAccessor, CampaignIdAccessor>();
        builder.Services.AddTransient<ICrowdfundingCampaignChecker, CrowdfundingCampaignChecker>();
        builder.Services.AddTransient<ICrowdfundingCampaignContentCopier, CrowdfundingCampaignContentCopier>();
        builder.Services.AddSingleton<IElementLinkFormatter, ElementLinkFormatter>();
        builder.Services.AddSingleton<IElementLinkRedirectAccessor, ElementLinkRedirectAccessor>();
        builder.Services.AddSingleton<INisab, Nisab>();
        builder.Services.AddSingleton<IPersonalLinkAuthorizations, PersonalLinkAuthorizations>();
        builder.Services.AddSingleton<IPersonalLinkExchange, PersonalLinkExchange>();
        builder.Services.AddScoped<IPersonalLinkRecords, PersonalLinkRecords>();
        builder.Services.AddTransient<IPlatformsContentTypeSeeder, PlatformsContentTypeSeeder>();
        builder.Services.AddTransient<IPlatformsDataTypeSeeder, PlatformsDataTypeSeeder>();
        builder.Services.AddSingleton<IPlatformsLanguageResolver, PlatformsLanguageResolver>();
        builder.Services.AddSingleton<IPlatformsMediaUrlBuilder, PlatformsMediaUrlBuilder>();
        builder.Services.AddSingleton<IPlatformsPageAccessor, PlatformsPageAccessor>();
        builder.Services.AddTransient<IPlatformsSchemaAudit, PlatformsSchemaAudit>();
        builder.Services.AddSingleton<ITagHelperComponent, PlatformsTagHelperComponent>();
        builder.Services.AddSingleton<ITagValuesAccessor, TagValuesAccessor>();
        
        builder.Services.AddScoped<PersonalLinkMiddleware>();
        builder.Services.AddScoped<PlatformsCdnFailureMiddleware>();
        builder.Services.AddScoped<PlatformsJsMiddleware>();
        builder.Services.AddScoped<PlatformsTemplatesMiddleware>();
        
        RegisterAll(t => t.ImplementsInterface<ICampaignIdProvider>(),
                    t => builder.Services.AddTransient(typeof(ICampaignIdProvider), t));
        
        RegisterAll(t => t.ImplementsInterface<IPersonalLinkRecordType>(),
                    t => builder.Services.AddTransient(typeof(IPersonalLinkRecordType), t));

        RegisterAll(t => t.ImplementsInterface<IPlatformsPageContentPublisher>(),
                    t => builder.Services.AddTransient(typeof(IPlatformsPageContentPublisher), t));

        RegisterAll(t => t.ImplementsInterface<IPlatformsPagesChangedHandler>(),
                    t => builder.Services.AddTransient(typeof(IPlatformsPagesChangedHandler), t));
        
        builder.Services.Configure<UmbracoPipelineOptions>(opt => {
            var filter = new UmbracoPipelineFilter(nameof(PersonalLinkMiddleware));

            filter.PrePipeline = app => app.UseMiddlewareWhenRunning<PersonalLinkMiddleware>();

            opt.AddFilter(filter);
        });

        builder.Services.Configure<UmbracoPipelineOptions>(opt => {
            var filter = new UmbracoPipelineFilter(nameof(PlatformsCdnFailureMiddleware));

            filter.PrePipeline = app => app.UseMiddlewareWhenRunning<PlatformsCdnFailureMiddleware>();

            opt.AddFilter(filter);
        });

        builder.Services.Configure<UmbracoPipelineOptions>(opt => {
            var filter = new UmbracoPipelineFilter(nameof(PlatformsJsMiddleware));

            filter.PrePipeline = app => app.UseMiddlewareWhenRunning<PlatformsJsMiddleware>();

            opt.AddFilter(filter);
        });

        builder.Services.Configure<UmbracoPipelineOptions>(opt => {
            var filter = new UmbracoPipelineFilter(nameof(PlatformsTemplatesMiddleware));

            filter.PostPipeline = app => app.UseMiddlewareWhenRunning<PlatformsTemplatesMiddleware>();

            opt.AddFilter(filter);
        });
    }
}