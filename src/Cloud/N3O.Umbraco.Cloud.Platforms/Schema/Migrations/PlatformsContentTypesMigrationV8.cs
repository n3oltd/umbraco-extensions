using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.ContentTypes;
using N3O.Umbraco.Extensions;
using System.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Infrastructure.Migrations;
using Descriptions = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Descriptions;
using Groups = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Groups;
using Shared = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.SharedDataTypes;

namespace N3O.Umbraco.Cloud.Platforms;

public class PlatformsContentTypesMigrationV8 : PlatformsContentTypesMigration {
    private readonly IContentTypeEditor _contentTypeEditor;

    public PlatformsContentTypesMigrationV8(IMigrationContext context, IContentTypeEditor contentTypeEditor)
        : base(context, contentTypeEditor) {
        _contentTypeEditor = contentTypeEditor;
    }

    protected override void Migrate() {
        var designer = ForExisting(PlatformsConstants.Offerings.Fund);
        var locked = GetLockedGroup(designer);

        locked.ContentmentDataList(AliasHelper<OfferingContent>.PropertyAlias(x => x.LockedGiftType))
              .DataType(Shared.GiftType)
              .Description(Descriptions.LockedGiftType);

        locked.Decimal(AliasHelper<OfferingContent>.PropertyAlias(x => x.LockedAmount))
              .DataType(Shared.Money)
              .Description(Descriptions.LockedAmount);

        designer.Save();
    }

    private IPropertyContainerBuilder GetLockedGroup(IContentTypeDesigner designer) {
        var hasGeneralTab = _contentTypeEditor.Find(PlatformsConstants.Offerings.Fund)
                                              .CompositionPropertyGroups
                                              .Any(x => x.Type == PropertyGroupType.Tab && x.Name == Groups.General);

        return hasGeneralTab
                   ? designer.Tab(Groups.General).Group(Groups.Locked)
                   : designer.Group(Groups.Locked);
    }
}
