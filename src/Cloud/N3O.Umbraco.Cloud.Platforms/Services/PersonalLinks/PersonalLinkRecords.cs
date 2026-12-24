using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Exceptions;
using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Context;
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

    private static readonly IReadOnlyDictionary<string, object> None = new Dictionary<string, object>();

    private readonly Lazy<ClientFactory<PlatformsConnectClient>> _clientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<PersonalLinkRecords> _logger;
    private readonly IPersonalLinkAuthorizations _personalLinkAuthorizations;
    private readonly IPersonalLinkExchange _personalLinkExchange;
    private readonly IReadOnlyList<IPersonalLinkRecordType> _recordTypes;
    private readonly UserCookie _userCookie;
    private Task<IReadOnlyDictionary<string, object>> _models;

    public PersonalLinkRecords(Lazy<ClientFactory<PlatformsConnectClient>> clientFactory,
                               IHttpContextAccessor httpContextAccessor,
                               ILogger<PersonalLinkRecords> logger,
                               IPersonalLinkAuthorizations personalLinkAuthorizations,
                               IPersonalLinkExchange personalLinkExchange,
                               IEnumerable<IPersonalLinkRecordType> recordTypes,
                               UserCookie userCookie) {
        _clientFactory = clientFactory;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        _personalLinkAuthorizations = personalLinkAuthorizations;
        _personalLinkExchange = personalLinkExchange;
        _recordTypes = recordTypes.ToList();
        _userCookie = userCookie;
    }

    public async Task<T> GetAsync<T>(string model, CancellationToken cancellationToken = default) where T : class {
        var models = await GetModelsAsync(cancellationToken);

        return models.GetValueOrDefault(model) as T;
    }

    public Task<IReadOnlyDictionary<string, object>> GetModelsAsync(CancellationToken cancellationToken = default) {
        _models ??= FetchModelsAsync(cancellationToken);

        return _models;
    }

    private async Task<object> FetchAccountAsync(string bearerToken, CancellationToken cancellationToken) {
        var client = _clientFactory.Value.Create(CloudApiTypes.Connect, bearerToken);
        var res = await client.InvokeAsync(x => x.GetPlatformsAccountAsync(PublishingStage, cancellationToken));

        return res.Account;
    }

    private async Task<IReadOnlyDictionary<string, object>> FetchModelsAsync(CancellationToken cancellationToken) {
        var query = _httpContextAccessor.HttpContext?.Request.Query;
        var named = _recordTypes.Select(x => (RecordType: x, Id: EntityId.TryParse(query?[x.Parameter])))
                                .Where(x => x.Id != null)
                                .ToList();

        if (!named.Any()) {
            return None;
        }

        try {
            return await FetchModelsAsync(named, _userCookie.GetValue(), cancellationToken) ??
                   await FetchModelsAsync(named, await RenewBearerAsync(named, cancellationToken), cancellationToken) ??
                   None;
        } catch (OperationCanceledException ex) {
            _logger.LogWarning(ex, "Timed out loading the records a personal link names");

            return None;
        } catch (Exception ex) {
            _logger.LogError(ex, "Could not load the records a personal link names: {Error}", ex.Message);

            return None;
        }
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
            models[PlatformsConstants.PersonalLinks.Models.Account] = await account;

            foreach (var (key, model) in (await records).SelectMany(x => x)) {
                models[key] = model;
            }

            return models;
        } catch (CloudApiException ex) when (IsRefused(ex)) {
            return null;
        }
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
