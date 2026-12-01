using Refit;
using System;
using System.Net;

namespace N3O.Umbraco.Newsletters.Mailchimp.Extensions;

public static class MailchimpExceptionExtensions {
    public static bool IsInvalidApiKey(this Exception exception) {
        return exception is ApiException { StatusCode: HttpStatusCode.Unauthorized };
    }

    public static bool IsNotFound(this Exception exception) {
        return exception is ApiException { StatusCode: HttpStatusCode.NotFound };
    }
}
