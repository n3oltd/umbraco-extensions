using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.ContentTypes;
using N3O.Umbraco.Extensions;
using Umbraco.Cms.Infrastructure.Migrations;
using DataTypeNames = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypes;
using Tabs = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Tabs;

namespace N3O.Umbraco.Cloud.Platforms;

public class PlatformsContentTypesMigrationV8 : PlatformsContentTypesMigration {
    public PlatformsContentTypesMigrationV8(IMigrationContext context, IContentTypeEditor contentTypeEditor)
        : base(context, contentTypeEditor) { }

    protected override void Migrate() {
        AddCrowdfundingCampaignAllowedOfferings();
    }

    private void AddCrowdfundingCampaignAllowedOfferings() {
        if (!Exists(PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.Alias)) {
            return;
        }

        var designer = ForExistingDocument<CrowdfundingCampaignContent>();

        designer.Tab(Tabs.CrowdfundingCampaign)
                .BlockList(x => x.AllowedOfferings)
                .DataType(DataTypeNames.AllowedOfferings);

        designer.Save();
    }
}
