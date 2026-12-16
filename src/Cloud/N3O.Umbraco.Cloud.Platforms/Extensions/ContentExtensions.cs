using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.Extensions;

public static class ContentExtensions {
    public static Guid? GetCampaignKey(this ContentProperties content) {
        var alias = PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.Properties.Campaign;

        return ParseCampaignKey(content.GetPropertyValueByAlias<string>(alias));
    }

    public static Guid? GetCampaignKey(this IContent content) {
        var alias = PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.Properties.Campaign;

        return ParseCampaignKey(content.GetValue<string>(alias));
    }

    public static string GetContentSyncStamp(this IContent content) {
        var alias = AliasHelper<CrowdfundingCampaignContent>.PropertyAlias(x => x.ContentSyncStamp);

        if (HasContentSyncStamp(content, alias)) {
            return content.GetValue<string>(alias);
        } else {
            return null;
        }
    }

    public static string GetDataListItem(this IPublishedElement element, string alias) {
        var value = element.GetProperty(alias)?.GetSourceValue();

        if (value is IEnumerable<object> items) {
            return items.FirstOrDefault()?.ToString();
        } else {
            return GetDataListItem(value?.ToString());
        }
    }

    public static bool HasPlatformsUrl(this IContent content, IContentTypeService contentTypeService) {
        return content.IsCampaign(contentTypeService) ||
               content.IsCrowdfundingCampaign() ||
               content.IsOffering(contentTypeService);
    }

    public static bool IsCampaign(this IContent content, IContentTypeService contentTypeService) {
        return HasComposition(contentTypeService, content, AliasHelper<CampaignContent>.ContentTypeAlias());
    }

    public static bool IsCrossSell(this IContent content, IContentTypeService contentTypeService) {
        return HasComposition(contentTypeService, content, AliasHelper<CrossSellContent>.ContentTypeAlias());
    }

    public static bool IsCrowdfundingCampaign(this IContent content) {
        return content.ContentType.Alias == PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.Alias;
    }

    public static bool IsFeed(this IContent content) {
        return content.ContentType.Alias == PlatformsConstants.Feeds.Feed.Alias;
    }

    public static bool IsFeeds(this IContent content) {
        return content.ContentType.Alias == PlatformsConstants.Feeds.Alias;
    }

    public static bool IsFeedItem(this IContent content, IContentTypeService contentTypeService) {
        return HasComposition(contentTypeService, content, PlatformsConstants.Feeds.Item.Alias);
    }

    public static bool IsOffering(this IContent content, IContentTypeService contentTypeService) {
        return HasComposition(contentTypeService, content, AliasHelper<OfferingContent>.ContentTypeAlias());
    }

    public static bool IsQurbaniSeasonContent(this IContent content) {
        return content.ContentType.Alias.EqualsInvariant(PlatformsConstants.Qurbani.Season.Alias);
    }
    
    public static bool IsQurbaniSeasonCategoryContent(this IContent content) {
        return content.ContentType.Alias.EqualsInvariant(PlatformsConstants.Qurbani.Season.Category.Alias);
    }

    public static bool IsZakatCalculatorSettings(this IContent content) {
        return content.ContentType.Alias.EqualsInvariant(PlatformsConstants.Zakat.Settings.Calculator.Alias);
    }

    public static bool IsZakatCalculatorSection(this IContent content) {
        return content.ContentType.Alias.EqualsInvariant(PlatformsConstants.Zakat.Settings.Calculator.Section.Alias);
    }

    public static bool IsZakatCalculatorField(this IContent content) {
        return content.ContentType.Alias.EqualsInvariant(PlatformsConstants.Zakat.Settings.Calculator.Field.Alias);
    }

    public static void SetContentSyncStamp(this IContent content, string stamp) {
        var alias = AliasHelper<CrowdfundingCampaignContent>.PropertyAlias(x => x.ContentSyncStamp);

        if (HasContentSyncStamp(content, alias)) {
            content.SetValue(alias, stamp);
        }
    }

    public static void SetEmbedCode(this IContent content, string alias, string embedCode) {
        if (content.HasProperty(alias)) {
            content.SetValue(alias, embedCode);
        }
    }

    private static string GetDataListItem(string value) {
        if (value.DetectIsJson()) {
            return (JToken.Parse(value) as JArray)?.FirstOrDefault()?.ToString();
        } else {
            return value;
        }
    }

    private static bool HasComposition(IContentTypeService contentTypeService,
                                       IContent content,
                                       string compositionAlias) {
        var contentType = contentTypeService.Get(content.ContentTypeId);

        return contentType.CompositionAliases().Contains(compositionAlias, true);
    }

    private static bool HasContentSyncStamp(IContent content, string alias) {
        var property = content.HasProperty(alias) ? content.Properties[alias] : null;

        return property != null && !property.PropertyType.VariesByCulture();
    }

    private static Guid? ParseCampaignKey(string value) {
        if (!value.HasValue()) {
            return null;
        } else if (Guid.TryParse(GetDataListItem(value), out var campaignKey)) {
            return campaignKey;
        } else {
            return null;
        }
    }
}
