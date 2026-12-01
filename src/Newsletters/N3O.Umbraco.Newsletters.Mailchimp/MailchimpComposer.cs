using Mailchimp.Marketing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using N3O.Umbraco.Composing;
using N3O.Umbraco.Content;
using N3O.Umbraco.Localization;
using N3O.Umbraco.Newsletters.Mailchimp.Content;
using System.Linq;
using Umbraco.Cms.Core.DependencyInjection;

namespace N3O.Umbraco.Newsletters.Mailchimp;

public class MailchimpComposer : Composer {
    public override void Compose(IUmbracoBuilder builder) {
        builder.Services.AddTransient<INewslettersClient>(serviceProvider => {
            var logger = serviceProvider.GetRequiredService<ILogger<MailchimpNewslettersClient>>();
            var textFormatter = serviceProvider.GetRequiredService<ITextFormatter>();
            var contentCache = serviceProvider.GetRequiredService<IContentCache>();
            var settings = contentCache.Single<MailchimpSettingsContent>();
            var baseUrl = GetBaseUrl(settings.ApiKey);
            var clientOptions = new ClientOptions { BaseUrl = baseUrl };
            var mailchimpClient = new MailchimpClient(settings.ApiKey, clientOptions);
            var client = new MailchimpNewslettersClient(logger, textFormatter, mailchimpClient, settings.AudienceId);

            return client;
        });
    }

    private string GetBaseUrl(string apiKey) {
        var dataCenter = apiKey?.Split('-').Last();

        return $"https://{dataCenter}.api.mailchimp.com";
    }
}
