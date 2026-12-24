using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Context;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public class PersonalLinkRecords : IPersonalLinkRecords {
    private readonly ClientFactory<PlatformsConnectClient> _clientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<PersonalLinkRecords> _logger;
    private readonly IReadOnlyList<IPersonalLinkRecordType> _recordTypes;
    private readonly UserCookie _userCookie;
    private Task<IReadOnlyDictionary<string, object>> _models;

    public PersonalLinkRecords(ClientFactory<PlatformsConnectClient> clientFactory,
                               IHttpContextAccessor httpContextAccessor,
                               ILogger<PersonalLinkRecords> logger,
                               IEnumerable<IPersonalLinkRecordType> recordTypes,
                               UserCookie userCookie) {
        _clientFactory = clientFactory;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        _recordTypes = recordTypes.ToList();
        _userCookie = userCookie;
    }

    public Task<IReadOnlyDictionary<string, object>> GetModelsAsync() {
        _models ??= FetchModelsAsync();

        return _models;
    }

    private async Task<IReadOnlyDictionary<string, object>> FetchModelsAsync() {
        var query = _httpContextAccessor.HttpContext.Request.Query;
        var bearerToken = _userCookie.GetValue();
        var named = _recordTypes.Where(x => query[x.Parameter].ToString().HasValue()).ToList();
        var models = new Dictionary<string, object>();

        if (!bearerToken.HasValue() || !named.Any()) {
            return models;
        }

        try {
            foreach (var recordType in named) {
                foreach (var (key, model) in await recordType.FetchModelsAsync(query[recordType.Parameter], bearerToken)) {
                    models[key] = model;
                }
            }

            var client = _clientFactory.Create(CloudApiTypes.Connect, bearerToken);
            var res = await client.InvokeAsync(x => x.GetPlatformsAccountAsync("live"));

            models["account"] = res.Account;

            return models;
        } catch (Exception ex) {
            _logger.LogWarning(ex, "Could not load the records a personal link names: {Error}", ex.Message);

            return new Dictionary<string, object>();
        }
    }
}
