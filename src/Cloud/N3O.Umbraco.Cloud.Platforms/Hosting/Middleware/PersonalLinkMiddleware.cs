using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using N3O.Umbraco.Cloud.Platforms.Context;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Hosting;

public class PersonalLinkMiddleware : IMiddleware {
    private static readonly Regex AuthorizationPattern = new("^[A-Za-z0-9_-]{51,2048}$", RegexOptions.CultureInvariant);

    private readonly ILogger<PersonalLinkMiddleware> _logger;
    private readonly IPersonalLinkAuthorizations _personalLinkAuthorizations;
    private readonly IPersonalLinkExchange _personalLinkExchange;
    private readonly IReadOnlyList<IPersonalLinkRecordType> _recordTypes;
    private readonly UserCookie _userCookie;

    public PersonalLinkMiddleware(ILogger<PersonalLinkMiddleware> logger,
                                  IPersonalLinkAuthorizations personalLinkAuthorizations,
                                  IPersonalLinkExchange personalLinkExchange,
                                  IEnumerable<IPersonalLinkRecordType> recordTypes,
                                  UserCookie userCookie) {
        _logger = logger;
        _personalLinkAuthorizations = personalLinkAuthorizations;
        _personalLinkExchange = personalLinkExchange;
        _recordTypes = recordTypes.ToList();
        _userCookie = userCookie;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next) {
        var request = context.Request;
        var isRead = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);
        var accountAuthorization = isRead ? FindAccountAuthorization(request.Query) : null;

        if (accountAuthorization.HasValue()) {
            // Taken off the request first, so nothing that logs the request from here on can record it
            request.QueryString = Without(request.Query, PlatformsConstants.PersonalLinks.AuthorizationParameter);

            KeepPrivate(context.Response);

            var session = await ExchangeAsync(accountAuthorization, context.RequestAborted);

            if (session != null) {
                _userCookie.SetValue(context.Response.Cookies, session.BearerToken, session.Lifetime);

                NameRecords(request, session.References, accountAuthorization);
            }

            context.Response.Redirect(GetAddress(request));
        } else {
            if (isRead && _recordTypes.Any(x => request.Query.ContainsKey(x.Parameter))) {
                KeepPrivate(context.Response);
            }

            await next(context);
        }
    }

    private async Task<PersonalLinkSession> ExchangeAsync(string accountAuthorization,
                                                          CancellationToken cancellationToken) {
        try {
            return await _personalLinkExchange.ExchangeAsync(accountAuthorization, cancellationToken);
        } catch (Exception ex) {
            _logger.LogError(ex, "Could not exchange a personal link: {Error}", ex.Message);

            return null;
        }
    }

    private string FindAccountAuthorization(IQueryCollection query) {
        var value = query[PlatformsConstants.PersonalLinks.AuthorizationParameter].ToString();

        return AuthorizationPattern.IsMatch(value) ? value : null;
    }

    private string GetAddress(HttpRequest request) {
        // A path that keeps two leading slashes would redirect to another host
        var path = new PathString($"/{request.Path.Value?.TrimStart('/')}");

        return UriHelper.BuildRelative(request.PathBase, path, request.QueryString);
    }

    private void KeepPrivate(HttpResponse response) {
        response.Headers.CacheControl = "private, no-store";
        response.Headers["Referrer-Policy"] = "no-referrer";
    }

    private void NameRecords(HttpRequest request,
                             IReadOnlyList<PersonalLinkReference> references,
                             string accountAuthorization) {
        foreach (var recordType in _recordTypes) {
            var reference = references.FirstOrDefault(x => x.Type.EqualsInvariant(recordType.ReferenceType));

            if (reference != null) {
                request.QueryString = Without(request.Query, recordType.Parameter).Add(recordType.Parameter,
                                                                                       reference.Id.ToString());

                _personalLinkAuthorizations.Keep(reference.Id, accountAuthorization);
            }
        }
    }

    private QueryString Without(IEnumerable<KeyValuePair<string, StringValues>> query, string parameter) {
        return QueryString.Create(query.Where(x => !x.Key.EqualsInvariant(parameter)));
    }
}
