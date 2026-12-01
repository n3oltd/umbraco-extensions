using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.ContentTypes;
using N3O.Umbraco.Extensions;
using Umbraco.Cms.Infrastructure.Migrations;
using Groups = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Groups;
using Names = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Names;
using Shared = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.SharedDataTypes;

namespace N3O.Umbraco.Cloud.Platforms;

public class PlatformsContentTypesMigrationV7 : PlatformsContentTypesMigration {
    public PlatformsContentTypesMigrationV7(IMigrationContext context, IContentTypeEditor contentTypeEditor)
        : base(context, contentTypeEditor) { }

    protected override void Migrate() {
        AddDonationFormStateFixedGiftType();
    }

    private void AddDonationFormStateFixedGiftType() {
        var designer = ForExisting(PlatformsConstants.DonationFormState.CompositionAlias);
        var fixedGiftTypeAlias = AliasHelper<DonationFormStateContent>.PropertyAlias(x => x.FixedGiftType);

        designer.Group(Groups.Options)
                .ContentmentDataList(fixedGiftTypeAlias)
                .Name(Names.GiftType)
                .DataType(Shared.GiftType);

        designer.Save();
    }
}
