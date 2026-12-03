using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.ContentTypes;
using N3O.Umbraco.DataTypes;
using N3O.Umbraco.Extensions;
using System;
using System.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Descriptions = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Descriptions;
using Groups = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Groups;
using Names = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Names;
using Shared = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.SharedDataTypes;
using UmbracoSecurity = Umbraco.Cms.Core.Constants.Security;

namespace N3O.Umbraco.Cloud.Platforms;

public class PlatformsContentTypesMigrationV7 : PlatformsContentTypesMigration {
    private static readonly string DonationItemAlias =
        AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.DonationItem);

    private static readonly string FixedGiftTypeAlias =
        AliasHelper<FundDonationFormStateContent>.PropertyAlias(x => x.FixedGiftType);

    private readonly IContentTypeService _contentTypeService;
    private readonly IDataTypeEditor _dataTypeEditor;

    public PlatformsContentTypesMigrationV7(IMigrationContext context,
                                            IContentTypeEditor contentTypeEditor,
                                            IContentTypeService contentTypeService,
                                            IDataTypeEditor dataTypeEditor)
        : base(context, contentTypeEditor) {
        _contentTypeService = contentTypeService;
        _dataTypeEditor = dataTypeEditor;
    }

    protected override void Migrate() {
        if (!Exists(PlatformsConstants.DonationFormState.Fund)) {
            return;
        }

        if (_dataTypeEditor.Find(Shared.GiftType) == null) {
            throw new DataTypeNotFoundException(Shared.GiftType,
                                                PlatformsConstants.DonationFormState.Fund,
                                                FixedGiftTypeAlias,
                                                "Import it from the site's uSync DataTypes folder " +
                                                "(GiftTypeDataList01.config), then restart the site");
        }

        AddFundDonationFormStateFixedGiftType();
    }

    private void AddFundDonationFormStateFixedGiftType() {
        var designer = ForExisting(PlatformsConstants.DonationFormState.Fund);

        designer.Group(Groups.General)
                .ContentmentDataList(FixedGiftTypeAlias)
                .Name(Names.FixedGiftType)
                .DataType(Shared.GiftType)
                .Description(Descriptions.FixedGiftType);

        designer.Save();

        var contentType = _contentTypeService.Get(PlatformsConstants.DonationFormState.Fund);
        var donationItem = contentType.PropertyTypes.SingleOrDefault(x => x.Alias == DonationItemAlias);

        if (donationItem == null) {
            return;
        }

        var group = contentType.PropertyGroups.Single(x => x.PropertyTypes.Contains(FixedGiftTypeAlias));

        foreach (var propertyType in group.PropertyTypes.Where(x => x.SortOrder > donationItem.SortOrder)) {
            propertyType.SortOrder++;
        }

        group.PropertyTypes.Single(x => x.Alias == FixedGiftTypeAlias).SortOrder = donationItem.SortOrder + 1;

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
