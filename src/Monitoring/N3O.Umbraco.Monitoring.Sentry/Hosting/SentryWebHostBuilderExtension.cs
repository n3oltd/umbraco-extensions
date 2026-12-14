using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using N3O.Umbraco.Composing;
using N3O.Umbraco.Hosting;
using N3O.Umbraco.Monitoring.Sentry.Extensions;

namespace N3O.Umbraco.Monitoring.Sentry;

public class SentryWebHostBuilderExtension : IWebHostBuilderExtension {
    public void Run(IWebHostBuilder webBuilder) {
        if (Composer.WebHostEnvironment.IsSentryEnabled()) {
            webBuilder.UseSentry(opt => {
                opt.MinimumEventLevel = LogLevel.Error;
                opt.MinimumBreadcrumbLevel = LogLevel.Error;
            });
        }
    }
}