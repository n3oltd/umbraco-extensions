using Serilog;
using Serilog.Configuration;
using Serilog.Events;

namespace N3O.Umbraco.Monitoring.Sentry;

public class SentryLoggerSettings : ILoggerSettings {
    public void Configure(LoggerConfiguration loggerConfiguration) {
        loggerConfiguration.WriteTo.Sentry(opt => {
            opt.MinimumEventLevel = LogEventLevel.Error;
        });
    }
}
