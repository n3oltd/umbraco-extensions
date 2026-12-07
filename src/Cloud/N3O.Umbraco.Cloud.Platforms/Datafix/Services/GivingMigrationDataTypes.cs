using N3O.Umbraco.DataTypes;
using N3O.Umbraco.Extensions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;
using DataTypeKeys = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypeKeys;
using DataTypeNames = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypes;
using UmbracoPropertyEditors = Umbraco.Cms.Core.Constants.PropertyEditors;

namespace N3O.Umbraco.Cloud.Platforms;

public static class GivingMigrationDataTypes {
    public static IDataType FindDonationFormList(IDataTypeService dataTypeService, IDataTypeEditor dataTypeEditor) {
        return PlatformsDataTypes.Find(dataTypeService,
                                       dataTypeEditor,
                                       DataTypeKeys.DonationFormList,
                                       DataTypeNames.DonationFormList);
    }

    public static string CheckDonationFormList(IDataType dataType, IContentTypeService contentTypeService) {
        if (dataType == null) {
            return "The data type " +
                   DataTypeNames.DonationFormList.Quote() +
                   " does not exist, so the schema seeder has not run";
        }

        if (!dataType.EditorAlias.EqualsInvariant(UmbracoPropertyEditors.Aliases.BlockList)) {
            return "The data type " +
                   dataType.Name.Quote() +
                   " uses editor " +
                   dataType.EditorAlias.Quote() +
                   " but the donation form picker must use " +
                   UmbracoPropertyEditors.Aliases.BlockList.Quote() +
                   ". The seeder leaves it as it is because its stored values would need converting too, so " +
                   "convert the data type and its values to Block List before running the migration";
        }

        var itemContentType = contentTypeService.Get(PlatformsConstants.DonationFormItems.Campaign);

        if (itemContentType == null) {
            return "The donation form item element type does not exist: " +
                   PlatformsConstants.DonationFormItems.Campaign;
        }

        var blocks = dataType.ConfigurationAs<BlockListConfiguration>()?.Blocks;

        if (!blocks.HasAny(x => x.ContentElementTypeKey == itemContentType.Key)) {
            return "The data type " +
                   dataType.Name.Quote() +
                   " does not allow the " +
                   PlatformsConstants.DonationFormItems.Campaign.Quote() +
                   " element type, so a rewritten donation form picker could not hold its campaign";
        }

        return null;
    }
}
