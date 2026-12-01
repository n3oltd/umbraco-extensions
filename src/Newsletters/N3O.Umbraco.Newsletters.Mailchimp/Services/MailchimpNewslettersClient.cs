using Mailchimp.Marketing;
using Microsoft.Extensions.Logging;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Localization;
using N3O.Umbraco.Newsletters.Mailchimp.Extensions;
using N3O.Umbraco.Newsletters.Models;
using OneOf;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Newsletters.Mailchimp;

public class MailchimpNewslettersClient : INewslettersClient {
    private readonly ILogger _logger;
    private readonly ITextFormatter _textFormatter;
    private readonly IMailchimpClient _mailchimpClient;
    private readonly string _audienceId;

    public MailchimpNewslettersClient(ILogger<MailchimpNewslettersClient> logger,
                                      ITextFormatter textFormatter,
                                      IMailchimpClient mailchimpClient,
                                      string audienceId) {
        _logger = logger;
        _textFormatter = textFormatter;
        _mailchimpClient = mailchimpClient;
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

            var request = CreateRequest(contact.Email, mergeValues);

            await _mailchimpClient.Lists.UpsertMemberAsync(request);

            return SubscribeResult.ForSuccess();
        } catch (Exception ex) {
            if (ex.IsInvalidApiKey()) {
                _logger.LogError(ex, "Mailchimp API key is invalid");
            } else if (ex.IsNotFound()) {
                _logger.LogError(ex, "Mailchimp audience not found");
            } else {
                _logger.LogError(ex, "Error subscribing {Email}", contact.Email);
            }

            return SubscribeResult.ForFailure(_textFormatter.Format<Strings>(s => s.GeneralError),
                                              ex.ToString());
        }
    }

    private UpsertMemberListsRequest CreateRequest(string email, IReadOnlyDictionary<string, string> mergeValues) {
        var subscriberHash = GetSubscriberHash(email);
        var request = new UpsertMemberListsRequest {
            ListId = _audienceId,
            SubscriberHash = subscriberHash,
            EmailAddress = email
        };

        request.Status = UpsertMemberListsRequestStatus.Subscribed;
        request.StatusIfNew = UpsertMemberListsRequestStatusIfNew.Subscribed;

        if (mergeValues.HasAny()) {
            request.MergeFields = mergeValues.ToDictionary(x => x.Key,
                                                           x => (OneOf<UpsertMemberListsRequestMergeFieldsValueAddr1, string, double>) x.Value);
        }

        return request;
    }

    private string GetSubscriberHash(string email) {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(email.ToLowerInvariant()));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public class Strings : CodeStrings {
        public string GeneralError => "Sorry, we could not subscribe you at this time";
    }
}
