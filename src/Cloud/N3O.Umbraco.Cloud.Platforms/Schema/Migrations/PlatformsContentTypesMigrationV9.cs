using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.ContentTypes;
using N3O.Umbraco.Extensions;
using Umbraco.Cms.Infrastructure.Migrations;
using DataTypeNames = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypes;
using Descriptions = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Descriptions;
using Groups = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Groups;

namespace N3O.Umbraco.Cloud.Platforms;

public class PlatformsContentTypesMigrationV9 : PlatformsContentTypesMigration {
    public PlatformsContentTypesMigrationV9(IMigrationContext context, IContentTypeEditor contentTypeEditor)
        : base(context, contentTypeEditor) { }

    protected override void Migrate() {
        var designer = ForExistingDocument<CrossSellContent>();

        designer.Group(Groups.Options)
                .ContentmentDataList(x => x.TargetOfferings)
                .DataType(DataTypeNames.OfferingsMultiple)
                .Description(Descriptions.CrossSellTargetOfferings);

        designer.Save();
    }
}
