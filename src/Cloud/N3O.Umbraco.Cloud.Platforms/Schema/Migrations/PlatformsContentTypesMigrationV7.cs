using N3O.Umbraco.Cloud.Platforms.Content;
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
        if (!Exists(PlatformsConstants.Campaigns.Telethon)) {
            return;
        }

        var designer = ForExistingDocument<TelethonCampaignContent>();

        designer.Group(Groups.Options)
                .TextBox(x => x.TelethonId)
                .Name(Names.EventsTelethonId)
                .DataType(Shared.TextBox)
                .Mandatory();

        designer.Save();
    }
}
