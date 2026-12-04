using Microsoft.Extensions.Logging;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Localization;
using N3O.Umbraco.Newsletters.Mailchimp.Clients;
using N3O.Umbraco.Newsletters.Mailchimp.Extensions;
using N3O.Umbraco.Newsletters.Models;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Newsletters.Mailchimp;

public class MailchimpNewslettersClient : INewslettersClient {
    private const string Subscribed = "subscribed";

    private readonly ILogger _logger;
    private readonly ITextFormatter _textFormatter;
    private readonly IMailchimpApiClient _apiClient;
    private readonly string _audienceId;

    public MailchimpNewslettersClient(ILogger<MailchimpNewslettersClient> logger,
                                      ITextFormatter textFormatter,
                                      IMailchimpApiClient apiClient,
                                      string audienceId) {
        _logger = logger;
        _textFormatter = textFormatter;
        _apiClient = apiClient;
        _audienceId = audienceId;
    }

    public async Task<SubscribeResult> SubscribeAsync(IContact contact, CancellationToken cancellationToken = default) {
        try {
            var mergeValues = new Dictionary<string, string>();

            if (contact.FirstName.HasValue()) {
                mergeValues["FNAME"] = contact.FirstName;
            }

            if (contact.LastName.HasValue()) {
                mergeValues["LNAME"] = contact.LastName;
            }

            var subscriberHash = GetSubscriberHash(contact.Email);
            var member = CreateMember(contact.Email, mergeValues);

            await _apiClient.AddOrUpdateMemberAsync(_audienceId, subscriberHash, member, cancellationToken);

            return SubscribeResult.ForSuccess();
        } catch (Exception ex) {
            var errorDetails = ex.GetErrorDetails();

            if (ex.IsInvalidApiKey()) {
                _logger.LogError(ex, "Mailchimp API key is invalid");
            } else if (ex.IsNotFound()) {
                _logger.LogError(ex, "Mailchimp audience not found");
            } else {
                _logger.LogError(ex, "Error subscribing {Email}: {ErrorDetails}", contact.Email, errorDetails);
            }

            return SubscribeResult.ForFailure(_textFormatter.Format<Strings>(s => s.GeneralError), errorDetails);
        }
    }

    private ApiMemberReq CreateMember(string email, Dictionary<string, string> mergeValues) {
        var member = new ApiMemberReq();
        member.EmailAddress = email;
        member.Status = Subscribed;
        member.StatusIfNew = Subscribed;
        member.MergeFields = mergeValues;

        return member;
    }

    private string GetSubscriberHash(string email) {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(email.ToLowerInvariant()));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public class Strings : CodeStrings {
        public string GeneralError => "Sorry, we could not subscribe you at this time";
    }
}
