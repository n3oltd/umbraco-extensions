using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Exceptions;
using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Context;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public class PersonalLinkRecords : IPersonalLinkRecords {
    private const string PublishingStage = "live";

    private readonly Lazy<ClientFactory<PlatformsConnectClient>> _clientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<PersonalLinkRecords> _logger;
    private readonly IPersonalLinkAuthorizations _personalLinkAuthorizations;
    private readonly IPersonalLinkExchange _personalLinkExchange;
    private readonly PersonalLinkCookie _personalLinkCookie;
    private readonly IReadOnlyList<IPersonalLinkRecordType> _recordTypes;
    private Task<PersonalLinkRecordsResult> _result;

    public PersonalLinkRecords(Lazy<ClientFactory<PlatformsConnectClient>> clientFactory,
                               IHttpContextAccessor httpContextAccessor,
                               ILogger<PersonalLinkRecords> logger,
                               IPersonalLinkAuthorizations personalLinkAuthorizations,
                               PersonalLinkCookie personalLinkCookie,
                               IPersonalLinkExchange personalLinkExchange,
                               IEnumerable<IPersonalLinkRecordType> recordTypes) {
        _clientFactory = clientFactory;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        _personalLinkAuthorizations = personalLinkAuthorizations;
        _personalLinkCookie = personalLinkCookie;
        _personalLinkExchange = personalLinkExchange;
        _recordTypes = recordTypes.ToList();
    }

    public async Task<T> GetAsync<T>(string model) where T : class {
        var models = await GetModelsAsync();

        return models.GetValueOrDefault(model) as T;
    }

    public async Task<IReadOnlyDictionary<string, object>> GetModelsAsync() {
        var result = await GetResultAsync();

        return result.Models;
    }

    public async Task<bool> IsUnavailableAsync() {
        var result = await GetResultAsync();

        return result.IsUnavailable;
    }

    private async Task<object> FetchAccountAsync(string bearerToken, CancellationToken cancellationToken) {
        var client = _clientFactory.Value.Create(CloudApiTypes.Connect, bearerToken);
        var res = await client.InvokeAsync(x => x.GetPlatformsAccountAsync(PublishingStage, cancellationToken));

        return res.Account;
    }

    private async Task<IReadOnlyDictionary<string, object>> FetchModelsAsync(IReadOnlyList<(IPersonalLinkRecordType RecordType, EntityId Id)> named,
                                                                             string bearerToken,
                                                                             CancellationToken cancellationToken) {
        if (!bearerToken.HasValue()) {
            return null;
        }

        try {
            var account = FetchAccountAsync(bearerToken, cancellationToken);
            var records = Task.WhenAll(named.Select(x => x.RecordType.FetchModelsAsync(x.Id,
                                                                                       bearerToken,
                                                                                       cancellationToken)));

            await Task.WhenAll(account, records);

            var models = new Dictionary<string, object>();
            models[PlatformsConstants.PersonalLinks.Models.Account] = (await account).WithoutTemplateSyntax();

            foreach (var (key, model) in (await records).SelectMany(x => x)) {
                models[key] = model.WithoutTemplateSyntax();
            }

            return models;
        } catch (CloudApiException ex) when (IsRefused(ex)) {
            return null;
        }
    }

    private async Task<PersonalLinkRecordsResult> FetchResultAsync() {
        var httpContext = _httpContextAccessor.HttpContext;
        var query = httpContext?.Request.Query;
        var pendingId = EntityId.TryParse(query?[PlatformsConstants.PersonalLinks.AuthorizationParameter]);
        var named = _recordTypes.Select(x => (RecordType: x, Id: EntityId.TryParse(query?[x.Parameter])))
                                .Where(x => x.Id != null)
                                .ToList();

        if (pendingId != null && _personalLinkAuthorizations.Get(pendingId).HasValue()) {
            return PersonalLinkRecordsResult.ForUnavailable();
        }

        if (!named.Any()) {
            return PersonalLinkRecordsResult.ForNone();
        }

        using (var timeLimit = CancellationTokenSource.CreateLinkedTokenSource(httpContext.RequestAborted)) {
            timeLimit.CancelAfter(PlatformsConstants.PersonalLinks.TimeLimit);

            try {
                var models = await FetchModelsAsync(named, _personalLinkCookie.GetValue(), timeLimit.Token) ??
                             await FetchModelsAsync(named, await RenewBearerAsync(named, timeLimit.Token), timeLimit.Token);

                return models != null ? PersonalLinkRecordsResult.ForModels(models) : PersonalLinkRecordsResult.ForNone();
            } catch (Exception) when (httpContext.RequestAborted.IsCancellationRequested) {
                return PersonalLinkRecordsResult.ForUnavailable();
            } catch (Exception ex) {
                _logger.LogError(ex, "Could not load the records a personal link names: {Error}", ex.Message);

                return PersonalLinkRecordsResult.ForUnavailable();
            }
        }
    }

    private Task<PersonalLinkRecordsResult> GetResultAsync() {
        _result ??= FetchResultAsync();

        return _result;
    }

    private bool IsRefused(CloudApiException exception) {
        var status = (HttpStatusCode) exception.GetProblemDetails(null).Status;

        return status.IsAnyOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.NotFound);
    }

    private async Task<string> RenewBearerAsync(IReadOnlyList<(IPersonalLinkRecordType RecordType, EntityId Id)> named,
                                                CancellationToken cancellationToken) {
        var accountAuthorization = named.Select(x => _personalLinkAuthorizations.Get(x.Id))
                                        .FirstOrDefault(x => x.HasValue());

        if (!accountAuthorization.HasValue()) {
            return null;
        }

        var session = await _personalLinkExchange.ExchangeAsync(accountAuthorization, cancellationToken);

        return session?.BearerToken;
    }
}
