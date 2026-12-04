using MimeKit.Text;
using N3O.Umbraco.Cloud.Extensions;
using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Models;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Json;
using N3O.Umbraco.Lookups;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public abstract class PreviewHtmlGenerator : IPreviewHtmlGenerator {
    private readonly ICdnClient _cdnClient;
    private readonly IJsonProvider _jsonProvider;
    private readonly ILookups _lookups;

    protected PreviewHtmlGenerator(ICdnClient cdnClient, IJsonProvider jsonProvider, ILookups lookups) {
        _cdnClient = cdnClient;
        _jsonProvider = jsonProvider;
        _lookups = lookups;
    }

    public bool CanGeneratePreview(string contentTypeAlias) {
        return contentTypeAlias.EqualsInvariant(ContentTypeAlias);
    }

    public async Task<(string ETag, string Html)> GeneratePreviewHtmlAsync(IReadOnlyDictionary<string, object> content) {
        var json = await GeneratePreviewJsonAsync(content);

        var etag = json.Sha1();
        var html = $"<n3o-donation-form-modal form-id='{Guid.NewGuid()}' preview='true' json='{HtmlUtils.HtmlEncode(json)}'></n3o-donation-form-modal>";

        return (etag, html);
    }

    protected T GetDataListValue<T>(IReadOnlyDictionary<string, object> content, string alias) where T : ILookup {
        if (content.ContainsKey(alias)) {
            var strValue = content[alias] .ToString();

            if (strValue.HasValue() && strValue != "[]") {
                var id = JArray.Parse(strValue)[0].ToString();

                return _lookups.FindById<T>(id);
            }
        }

        return default;
    }

    protected IReadOnlyList<T> GetDataListValues<T>(IReadOnlyDictionary<string, object> content, string alias)
        where T : ILookup {
        var strValue = content.ContainsKey(alias) ? content[alias]?.ToString() : null;

        if (!strValue.HasValue()) {
            return [];
        }

        return JArray.Parse(strValue).Select(x => _lookups.FindById<T>(x.ToString())).ExceptNull().ToList();
    }

    protected abstract string ContentTypeAlias { get; }

    protected abstract void PopulatePreviewData(IReadOnlyDictionary<string, object> content,
                                                Dictionary<string, object> previewData);

    private async Task<string> GeneratePreviewJsonAsync(IReadOnlyDictionary<string, object> content) {
        var previewData = new Dictionary<string, object>();

        previewData["FundStructure"] =  await _cdnClient.DownloadSubscriptionContentAsync<PublishedFundStructure>(SubscriptionFiles.FundStructure,
                                                                                                                  JsonSerializers.JsonProvider);

        previewData["Currencies"] = await _cdnClient.DownloadSubscriptionContentAsync<PublishedCurrencies>(SubscriptionFiles.Currencies,
                                                                                                           JsonSerializers.Simple);

        PopulatePreviewData(content, previewData);

        return _jsonProvider.SerializeObject(previewData);
    }
}