using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Json;
using N3O.Umbraco.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Extensions;
using ECommerceStage = N3O.Umbraco.Cloud.Platforms.Clients.ECommerceStage;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class UpdateCrossSellReqMapping : IMapDefinition {
    private readonly IJsonProvider _jsonProvider;
    private readonly IMediaUrl _mediaUrl;
    private readonly IPlatformsMediaUrlBuilder _mediaUrlBuilder;

    public UpdateCrossSellReqMapping(IJsonProvider jsonProvider,
                                     IMediaUrl mediaUrl,
                                     IPlatformsMediaUrlBuilder mediaUrlBuilder) {
        _jsonProvider = jsonProvider;
        _mediaUrl = mediaUrl;
        _mediaUrlBuilder = mediaUrlBuilder;
    }

    public void DefineMaps(IUmbracoMapper mapper) {
        mapper.Define<CrossSellContent, UpdateCrossSellReq>((_, _) => new UpdateCrossSellReq(), Map);
    }

    // Umbraco.Code.MapAll
    private void Map(CrossSellContent src, UpdateCrossSellReq dest, MapperContext ctx) {
        dest.Name = src.Name;
        dest.Order = src.Content().Parent().Children().FindIndex(x => x.Id == src.Content().Id);
        dest.Stage = src.Stage.ToEnum<ECommerceStage>();

        dest.Targeting = new CrossSellTargetingReq();
        dest.Targeting.Campaigns = GetPickedIds(src, x => x.TargetCampaigns);
        dest.Targeting.Offerings = GetPickedIds(src, x => x.TargetOfferings);

        if (src.TargetGiftTypes.HasAny()) {
            dest.Targeting.GiftTypes = src.TargetGiftTypes.Select(x => x.ToEnum<GiftType>().GetValueOrThrow()).ToList();
        }

        dest.Targeting.Threshold = GetAmount(src.TargetThreshold);

        dest.RelativeValue = GetCrossSellRelativeValueReq(src);

        dest.FormContent = src.FormContent.ToDonationFormContentReq(_mediaUrl, _mediaUrlBuilder);
        dest.FormState = ctx.Map<CrossSellContent, DonationFormStateReq>(src);

        if (src.Content().IsPublished()) {
            dest.Activate = true;
        }
    }

    private CrossSellRelativeValueReq GetCrossSellRelativeValueReq(CrossSellContent src) {
        if (src.Percentage.IsZero()) {
            return null;
        }

        var relativeValue = new CrossSellRelativeValueReq();
        relativeValue.Percentage = (double) (src.Percentage / 100m);
        relativeValue.Minimum = GetAmount(src.Minimum);
        relativeValue.Maximum = GetAmount(src.Maximum);

        return relativeValue;
    }

    private double? GetAmount(decimal amount) {
        if (amount.IsZero()) {
            return null;
        }

        return (double) amount;
    }

    private List<string> GetPickedIds<T>(CrossSellContent src, Expression<Func<CrossSellContent, IEnumerable<T>>> picker) {
        var alias = AliasHelper<CrossSellContent>.PropertyAlias(picker);
        var pickedIds = src.Content().GetProperty(alias)?.GetSourceValue() as string;

        return pickedIds.HasValue() ? _jsonProvider.DeserializeObject<List<string>>(pickedIds) : [];
    }
}
