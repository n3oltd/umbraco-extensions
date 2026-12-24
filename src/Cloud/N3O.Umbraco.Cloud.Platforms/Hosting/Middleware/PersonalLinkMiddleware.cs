using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using N3O.Umbraco.Cloud.Platforms.Context;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Hosting;

public class PersonalLinkMiddleware : IMiddleware {
    private static readonly Regex LinkPattern = new(@"^(?<authorization>[A-Za-z0-9_-]{51,2048})(\..*)?\z",
                                                    RegexOptions.CultureInvariant | RegexOptions.Singleline);

    private readonly ILogger<PersonalLinkMiddleware> _logger;
    private readonly IPersonalLinkAuthorizations _personalLinkAuthorizations;
    private readonly PersonalLinkCookie _personalLinkCookie;
    private readonly IPersonalLinkExchange _personalLinkExchange;
    private readonly IReadOnlyList<IPersonalLinkRecordType> _recordTypes;

    public PersonalLinkMiddleware(ILogger<PersonalLinkMiddleware> logger,
                                  IPersonalLinkAuthorizations personalLinkAuthorizations,
                                  PersonalLinkCookie personalLinkCookie,
                                  IPersonalLinkExchange personalLinkExchange,
                                  IEnumerable<IPersonalLinkRecordType> recordTypes) {
        _logger = logger;
        _personalLinkAuthorizations = personalLinkAuthorizations;
        _personalLinkCookie = personalLinkCookie;
        _personalLinkExchange = personalLinkExchange;
        _recordTypes = recordTypes.ToList();
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next) {
        var request = context.Request;
        var isRead = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);
        var parameter = request.Query[PlatformsConstants.PersonalLinks.AuthorizationParameter].ToString();
        var pendingId = isRead ? EntityId.TryParse(parameter) : null;
        var pendingLink = pendingId != null ? _personalLinkAuthorizations.Get(pendingId) : null;

        if (isRead && LinkPattern.IsMatch(parameter)) {
            // Taken off the request first, so nothing that logs the request from here on can record it
            request.QueryString = Without(request.Query, PlatformsConstants.PersonalLinks.AuthorizationParameter);

            await OpenAsync(context, next, parameter, null);
        } else if (pendingLink.HasValue()) {
            await OpenAsync(context, next, pendingLink, pendingId);
        } else {
            if (isRead && _recordTypes.Any(x => request.Query.ContainsKey(x.Parameter))) {
                KeepPrivate(context.Response);
            }

            await next(context);
        }
    }

    private void AddParameters(HttpRequest request, IReadOnlyDictionary<string, string> parameters) {
        var reserved = _recordTypes.Select(x => x.Parameter)
                                   .Concat(PlatformsConstants.PersonalLinks.AuthorizationParameter)
                                   .ToList();

        foreach (var (name, value) in parameters.Where(x => !reserved.Contains(x.Key, StringComparer.InvariantCultureIgnoreCase))) {
            request.QueryString = Without(request.Query, name).Add(name, value);
        }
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

    private async Task OpenAsync(HttpContext context,
                                 RequestDelegate next,
                                 string link,
                                 EntityId pendingId) {
        KeepPrivate(context.Response);

        try {
            using (var timeLimit = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted)) {
                timeLimit.CancelAfter(PlatformsConstants.PersonalLinks.TimeLimit);

                var session = await _personalLinkExchange.ExchangeAsync(link, timeLimit.Token);

                RedirectToRecords(context, session, link, pendingId);
            }
        } catch (Exception) when (context.RequestAborted.IsCancellationRequested) {
            return;
        } catch (Exception ex) {
            _logger.LogError(ex, "Could not exchange a personal link: {Error}", ex.Message);

            if (pendingId != null) {
                await next(context);
            } else {
                RedirectToPending(context, link);
            }
        }
    }

    private void RedirectToPending(HttpContext context, string link) {
        var pendingId = EntityId.New();

        _personalLinkAuthorizations.Keep(pendingId, link);

        context.Request.QueryString = context.Request.QueryString.Add(PlatformsConstants.PersonalLinks.AuthorizationParameter,
                                                                      pendingId.ToString());

        context.Response.Redirect(GetAddress(context.Request));
    }

    private void RedirectToRecords(HttpContext context,
                                   PersonalLinkSession session,
                                   string link,
                                   EntityId pendingId) {
        context.Request.QueryString = Without(context.Request.Query, PlatformsConstants.PersonalLinks.AuthorizationParameter);

        if (pendingId != null) {
            _personalLinkAuthorizations.Forget(pendingId);
        }

        if (session != null) {
            _personalLinkCookie.SetValue(context.Response.Cookies, session.BearerToken, session.Lifetime);

            AddParameters(context.Request, session.Parameters);
            NameRecords(context.Request,
                        session.References,
                        LinkPattern.Match(link).Groups["authorization"].Value);
        }

        context.Response.Redirect(GetAddress(context.Request));
    }

    private QueryString Without(IEnumerable<KeyValuePair<string, StringValues>> query, string parameter) {
        return QueryString.Create(query.Where(x => !x.Key.EqualsInvariant(parameter)));
    }
}
