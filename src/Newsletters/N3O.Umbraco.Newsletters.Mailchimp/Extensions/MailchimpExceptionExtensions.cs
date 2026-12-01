using Mailchimp.Marketing;
using System;
using System.Net;

namespace N3O.Umbraco.Newsletters.Mailchimp.Extensions;

public static class MailchimpExceptionExtensions {
    public static bool IsInvalidApiKey(this Exception exception) {
        return exception is MailchimpClientApiException { StatusCode: (int) HttpStatusCode.Unauthorized };
    }

    public static bool IsNotFound(this Exception exception) {
        return exception is MailchimpClientApiException { StatusCode: (int) HttpStatusCode.NotFound };
    }
}
