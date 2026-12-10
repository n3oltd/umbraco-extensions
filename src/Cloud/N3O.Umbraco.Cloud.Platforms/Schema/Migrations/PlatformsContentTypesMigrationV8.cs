using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.ContentTypes;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Utilities;
using System;
using System.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Extensions;
using Groups = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Groups;
using Names = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Names;
using Shared = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.SharedDataTypes;
using UmbracoSecurity = Umbraco.Cms.Core.Constants.Security;

namespace N3O.Umbraco.Cloud.Platforms;

public class PlatformsContentTypesMigrationV8 : PlatformsContentTypesMigration {
    private static readonly string[] DimensionAliases = [
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension1),
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension2),
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension3),
        AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.Dimension4)
    ];

    private static readonly string DonationItemAlias =
        AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.DonationItem);

    private static readonly string LockedAmountAlias =
        AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.LockedAmount);

    private static readonly string LockedGiftTypeAlias =
        AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.LockedGiftType);

    private readonly IContentTypeService _contentTypeService;
    private readonly IShortStringHelper _shortStringHelper;

    public PlatformsContentTypesMigrationV8(IMigrationContext context,
                                            IContentTypeEditor contentTypeEditor,
                                            IContentTypeService contentTypeService,
                                            IShortStringHelper shortStringHelper)
        : base(context, contentTypeEditor) {
        _contentTypeService = contentTypeService;
        _shortStringHelper = shortStringHelper;
    }

    protected override void Migrate() {
        if (Exists(PlatformsConstants.DonationFormState.CompositionAlias)) {
            MoveDimensionsToLockedGroup();
        }

        if (Exists(PlatformsConstants.DonationFormState.Fund)) {
            AddFundDonationFormStateLocks();
        }
    }

    private void AddFundDonationFormStateLocks() {
        var contentType = _contentTypeService.Get(PlatformsConstants.DonationFormState.Fund);

        EnsureLockedGroup(contentType, DonationItemAlias);

        Save(contentType);

        var designer = ForExisting(PlatformsConstants.DonationFormState.Fund);
        var locked = designer.Group(Groups.Locked);

        locked.ContentmentDataList(LockedGiftTypeAlias).Name(Names.GiftType).DataType(Shared.GiftType);
        locked.Decimal(LockedAmountAlias).Name(Names.Amount).DataType(Shared.Money);

        designer.Save();
    }

    private PropertyGroup EnsureLockedGroup(IContentType contentType, string anchorPropertyAlias) {
        var alias = GetLockedGroupAlias(contentType, anchorPropertyAlias);
        var group = contentType.PropertyGroups.FirstOrDefault(x => x.Alias.EqualsInvariant(alias));

        if (group == null) {
            contentType.AddPropertyGroup(alias, Groups.Locked);

            group = contentType.PropertyGroups.First(x => x.Alias.EqualsInvariant(alias));
            group.Key = UmbracoId.Deterministic(IdScope.ContentTypeContainer, contentType.Alias, alias);
            group.Type = PropertyGroupType.Group;
        }

        return group;
    }

    private string GetLockedGroupAlias(IContentType contentType, string anchorPropertyAlias) {
        var lockedAlias = Groups.Locked.ToSafeAlias(_shortStringHelper, true);
        var anchorGroup = contentType.PropertyGroups.FirstOrDefault(x => x.PropertyTypes.Contains(anchorPropertyAlias));
        var tabEnd = anchorGroup?.Alias.LastIndexOf('/') ?? -1;

        if (tabEnd < 0) {
            return lockedAlias;
        }

        return anchorGroup.Alias.Substring(0, tabEnd + 1) + lockedAlias;
    }

    private void MoveDimensionsToLockedGroup() {
        var contentType = _contentTypeService.Get(PlatformsConstants.DonationFormState.CompositionAlias);
        var dimensionAliases = DimensionAliases.Where(contentType.PropertyTypeExists).ToList();
        var group = EnsureLockedGroup(contentType, dimensionAliases.First());

        foreach (var dimensionAlias in dimensionAliases) {
            contentType.MovePropertyType(dimensionAlias, group.Alias);
        }

        Save(contentType);
    }

    private void Save(IContentType contentType) {
        var attempt = _contentTypeService.UpdateAsync(contentType, UmbracoSecurity.SuperUserKey)
                                         .GetAwaiter()
                                         .GetResult();

        if (!attempt.Success) {
            throw new Exception($"Failed to save content type {contentType.Alias.Quote()}: {attempt.Result}");
        }
    }
}
