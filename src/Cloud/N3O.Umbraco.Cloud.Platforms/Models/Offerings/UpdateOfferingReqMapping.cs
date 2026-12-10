using N3O.Umbraco.Cloud.Extensions;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Media;
using Slugify;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Cms.Core.Mapping;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Extensions;
using FundDimensionValues = N3O.Umbraco.Giving.Allocations.Models.FundDimensionValues;
using OurGiftType = N3O.Umbraco.Cloud.Platforms.Lookups.GiftType;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class UpdateOfferingReqMapping : IMapDefinition {
    public const string PageContentContext = nameof(PageContentContext);
    
    private readonly IMediaUrl _mediaUrl;
    private readonly IPlatformsMediaUrlBuilder _mediaUrlBuilder;
    private readonly ISlugHelper _slugHelper;

    public UpdateOfferingReqMapping(IMediaUrl mediaUrl,
                                    IPlatformsMediaUrlBuilder mediaUrlBuilder,
                                    ISlugHelper slugHelper) {
        _mediaUrl = mediaUrl;
        _mediaUrlBuilder = mediaUrlBuilder;
        _slugHelper = slugHelper;
    }
    
    public void DefineMaps(IUmbracoMapper mapper) {
        mapper.Define<OfferingContent, UpdateOfferingReq>((_, _) => new UpdateOfferingReq(), Map);
    }
    
    // Umbraco.Code.MapAll
    private void Map(OfferingContent src, UpdateOfferingReq dest, MapperContext ctx) {
        dest.Name = src.Name;
        dest.Notes = src.Notes;
        dest.Slug = _slugHelper.GeneratePlatformsSlug(src.Name);

        dest.FormContent = src.FormContent.ToDonationFormContentReq(_mediaUrl, _mediaUrlBuilder);
        
        dest.Order = new OfferingOrderReq();
        dest.Order.Order = src.Content().Parent().Children().FindIndex(x => x.Id == src.Content().Id);
        
        try {
            dest.Badges = ctx.Map<OfferingContent, IEnumerable<string>>(src).ToList();
        } catch {
            dest.Badges = [];
        }

        dest.Page = new ContentReq();
        dest.Page.SchemaAlias = PlatformsSystemSchema.Sys__offeringPage.ToEnumString();
        
        if (ctx.Items.TryGetValue(PageContentContext, out var value)) {
            var properties = ((IEnumerable<PropertyContentReq>) value).OrEmpty().Where(x => x.EditorHasValue());
            
            dest.Page.Properties = properties.ToList();
        }
        
        dest.FormState = ctx.Map<OfferingContent, DonationFormStateReq>(src);

        if (!src.FormState.CustomFormState.HasValue()) {
            var fundDimensions = new FundDimensionValues(src.FormState.Dimension1,
                                                         src.FormState.Dimension2,
                                                         src.FormState.Dimension3,
                                                         src.FormState.Dimension4);

            dest.FormState.LockedParameters = GetLockedParameters(fundDimensions,
                                                                  src.FormState.Fund?.LockedAmount ?? 0m,
                                                                  src.FormState.Fund?.LockedGiftType).ToList();
        }

        dest.Options = new OfferingOptionsReq();
        dest.Options.AllowCrowdfunding = src.AllowCrowdfunding;

        if (src.Content().IsPublished()) {
            dest.Activate = true;
        }
    }

    private static IReadOnlyList<DonationFormParameter> GetLockedParameters(IFundDimensionValues fundDimensions,
                                                                            decimal amount,
                                                                            OurGiftType giftType) {
        var lockedParameters = new List<DonationFormParameter>();

        if (amount.IsGreaterThanZero()) {
            lockedParameters.Add(DonationFormParameter.Amount);
        }

        if (fundDimensions.Dimension1 != null) {
            lockedParameters.Add(DonationFormParameter.FundDimension1);
        }

        if (fundDimensions.Dimension2 != null) {
            lockedParameters.Add(DonationFormParameter.FundDimension2);
        }

        if (fundDimensions.Dimension3 != null) {
            lockedParameters.Add(DonationFormParameter.FundDimension3);
        }

        if (fundDimensions.Dimension4 != null) {
            lockedParameters.Add(DonationFormParameter.FundDimension4);
        }

        if (giftType != null) {
            lockedParameters.Add(DonationFormParameter.GiftType);
        }

        return lockedParameters;
    }
}