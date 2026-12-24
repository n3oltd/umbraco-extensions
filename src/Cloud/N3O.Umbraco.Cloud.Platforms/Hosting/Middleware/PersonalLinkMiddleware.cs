using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using N3O.Umbraco.Cloud.Platforms.Context;
using N3O.Umbraco.Extensions;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Hosting;

public class PersonalLinkMiddleware : IMiddleware {
    private const string ExchangePath = "/api/connect/login/v1.0/exchangeAccountAuthorization";
    private const string LinkParameter = "a";

    private static readonly Regex LinkPattern = new(@"^[A-Za-z0-9_-]{51,}(\..*)?$", RegexOptions.CultureInvariant);

    private readonly ICloudUrl _cloudUrl;
    private readonly ICloudApiHttpClientFactory _httpClientFactory;
    private readonly ILogger<PersonalLinkMiddleware> _logger;
    private readonly IReadOnlyList<IPersonalLinkRecordType> _recordTypes;
    private readonly UserCookie _userCookie;

    public PersonalLinkMiddleware(ICloudUrl cloudUrl,
                                  ICloudApiHttpClientFactory httpClientFactory,
                                  ILogger<PersonalLinkMiddleware> logger,
                                  IEnumerable<IPersonalLinkRecordType> recordTypes,
                                  UserCookie userCookie) {
        _cloudUrl = cloudUrl;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _recordTypes = recordTypes.ToList();
        _userCookie = userCookie;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next) {
        var request = context.Request;
        var link = request.Query[LinkParameter].ToString();
        var isLink = HttpMethods.IsGet(request.Method) && LinkPattern.IsMatch(link);

        if (isLink || _recordTypes.Any(x => request.Query.ContainsKey(x.Parameter))) {
            context.Response.Headers.CacheControl = "private, no-store";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
        }

        if (isLink) {
            await OpenAsync(context, link);
        } else {
            await next(context);
        }
    }

    private void AddParameters(Dictionary<string, StringValues> query, string encodedParameters) {
        try {
            var parameters = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encodedParameters));

            foreach (var (name, value) in QueryHelpers.ParseQuery(parameters)) {
                if (_recordTypes.None(x => x.Parameter.EqualsInvariant(name))) {
                    query[name] = value;
                }
            }
        } catch (FormatException) { }
    }

    private async Task<JToken> ExchangeAsync(string accountAuthorization) {
        using (var httpClient = _httpClientFactory.CreateClient(null, null))
        using (var response = await httpClient.PostAsJsonAsync(_cloudUrl.ForConnectApi(ExchangePath),
                                                               new { accountAuthorization })) {
            response.EnsureSuccessStatusCode();

            return JToken.Parse(await response.Content.ReadAsStringAsync());
        }
    }

    private async Task OpenAsync(HttpContext context, string link) {
        var request = context.Request;
        var linkParts = link.Split('.', 2);
        var query = new Dictionary<string, StringValues>(request.Query, StringComparer.InvariantCultureIgnoreCase);

        AddParameters(query, linkParts.ElementAtOrDefault(1) ?? "");

        query.Remove(LinkParameter);

        try {
            var res = await ExchangeAsync(linkParts[0]);

            foreach (var recordType in _recordTypes) {
                var reference = res["references"]?.FirstOrDefault(x => (string) x["type"] == recordType.ReferenceType);

                if (reference != null) {
                    query[recordType.Parameter] = (string) reference["id"];
                }
            }

            _userCookie.SetValue(context.Response.Cookies,
                                 (string) res["token"]["accessToken"],
                                 TimeSpan.FromSeconds((int) res["token"]["expiresIn"]));
        } catch (Exception ex) {
            _logger.LogWarning(ex, "Could not exchange a personal link: {Error}", ex.Message);
        }

        // One leading slash only, as two would redirect to another host
        var path = new PathString($"/{request.Path.Value.TrimStart('/')}");

        context.Response.Redirect(UriHelper.BuildRelative(request.PathBase, path, QueryString.Create(query)));
    }
}
