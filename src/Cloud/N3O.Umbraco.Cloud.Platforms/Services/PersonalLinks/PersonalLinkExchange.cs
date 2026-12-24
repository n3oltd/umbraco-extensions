using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public class PersonalLinkExchange : IPersonalLinkExchange {
    private const string ServicePath = "/api/connect/login/v1.0/exchangeAccountAuthorization";

    private readonly ICloudApiHttpClientFactory _httpClientFactory;
    private readonly ICloudUrl _cloudUrl;

    public PersonalLinkExchange(ICloudApiHttpClientFactory httpClientFactory, ICloudUrl cloudUrl) {
        _httpClientFactory = httpClientFactory;
        _cloudUrl = cloudUrl;
    }

    public async Task<PersonalLinkSession> ExchangeAsync(string link,
                                                         CancellationToken cancellationToken = default) {
        var req = JsonConvert.SerializeObject(new { accountAuthorization = link });

        using (var httpClient = _httpClientFactory.CreateClient(null, null))
        using (var content = new StringContent(req, Encoding.UTF8, MediaTypeNames.Application.Json))
        using (var response = await httpClient.PostAsync(_cloudUrl.ForConnectApi(ServicePath),
                                                         content,
                                                         cancellationToken)) {
            if (response.StatusCode == HttpStatusCode.PreconditionFailed ||
                response.StatusCode == HttpStatusCode.UnprocessableEntity) {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return ToSession(JObject.Parse(await response.Content.ReadAsStringAsync(cancellationToken)));
        }
    }

    private PersonalLinkSession ToSession(JObject res) {
        var bearerToken = (string) res.SelectToken("token.accessToken");
        var expiresIn = (int?) res.SelectToken("token.expiresIn");

        if (!bearerToken.HasValue() || expiresIn == null) {
            throw new Exception("The exchange of an account authorization returned no token");
        }

        return new PersonalLinkSession(bearerToken,
                                       TimeSpan.FromSeconds(expiresIn.Value),
                                       ToParameters(res),
                                       ToReferences(res));
    }

    private IReadOnlyDictionary<string, string> ToParameters(JObject res) {
        var parameters = res["parameters"] as JObject;

        return parameters.OrEmpty(x => x.Properties()).ToDictionary(x => x.Name, x => (string) x.Value);
    }

    private IReadOnlyList<PersonalLinkReference> ToReferences(JObject res) {
        return (res["references"] as JArray).OrEmpty()
                                            .Select(x => new PersonalLinkReference((string) x["type"],
                                                                                   EntityId.TryParse((string) x["id"])))
                                            .Where(x => x.Type.HasValue() && x.Id != null)
                                            .ToList();
    }
}
