using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using N3O.Umbraco.Composing;
using N3O.Umbraco.Constants;
using N3O.Umbraco.Hosting;
using N3O.Umbraco.Monitoring.Sentry.Configuration;
using Sentry;
using Sentry.AspNetCore;
using Sentry.Extensibility;
using Sentry.Serilog;
using System;
using System.Collections.Generic;

namespace N3O.Umbraco.Monitoring.Sentry;

public class OurSentryOptions : IConfigureOptions<SentryAspNetCoreOptions> {
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;

    public OurSentryOptions(IServiceProvider serviceProvider, IConfiguration configuration) {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
    }

    public void Configure(SentryAspNetCoreOptions opt) {
        var config = new SentryConfiguration();

        _configuration.GetSection("Sentry").Bind(config);

        var httpContextAccessor = _serviceProvider.GetRequiredService<IHttpContextAccessor>();
        var rootProvider = _serviceProvider;

        opt.Dsn = config.Dsn;
        opt.AttachStacktrace = true;
        opt.ReportAssembliesMode = ReportAssembliesMode.InformationalVersion;
        opt.SendDefaultPii = false;
        opt.Environment = Composer.WebHostEnvironment.EnvironmentName;
        opt.Release = EnvironmentData.GetOurValue(EnvironmentVariables.Version);
        opt.DiagnosticLevel = SentryLevel.Error;
        opt.TracesSampleRate = config.TracesSampleRate;
        opt.TracesSampler = ctx => {
            var name = ctx.TransactionContext?.Name ?? "";
            var ignorePaths = config.TracesIgnorePaths ?? Array.Empty<string>();

            foreach (var ignore in ignorePaths) {
                if (name.Contains(ignore, StringComparison.OrdinalIgnoreCase)) {
                    return 0.0;
                }
            }

            return null;
        };
        opt.SetBeforeSend(SentryEventRateLimiter.BeforeSend);
        opt.SetBeforeSendLog(_ => null);
        opt.UseSerilog();

        opt.AddEventProcessorProvider(() => ResolveEventProcessors(httpContextAccessor, rootProvider));
    }

    private static IEnumerable<ISentryEventProcessor> ResolveEventProcessors(IHttpContextAccessor httpContextAccessor,
                                                                             IServiceProvider rootProvider) {
        var scope = httpContextAccessor.HttpContext?.RequestServices ?? rootProvider;

        return scope.GetServices<ISentryEventProcessor>();
    }
}
