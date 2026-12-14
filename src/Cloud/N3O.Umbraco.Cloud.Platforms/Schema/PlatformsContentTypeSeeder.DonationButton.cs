using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.ContentTypes;
using N3O.Umbraco.DataTypes;
using N3O.Umbraco.Extensions;
using DataTypeNames = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypes;
using Folders = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Folders;
using Shared = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.SharedDataTypes;
using Tabs = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Tabs;

namespace N3O.Umbraco.Cloud.Platforms;

public partial class PlatformsContentTypeSeeder {
    private void EnsureQuantityDataType() {
        if (HasDataType(DataTypeNames.Quantity)) {
            return;
        }

        var designer = _dataTypeEditor.NewNumeric(DataTypeNames.Quantity);

        designer.Min(1).Step(1);
        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId(DataTypeNames.Quantity);

        designer.Save();
    }

    private void SeedDonationButton() {
        EnsureQuantityDataType();

        var designer = _contentTypeEditor.NewDocument<DonationButtonContent>();

        designer.SetName("Donation Button");
        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();

        var tab = designer.Tab(Tabs.Donation);

        tab.ContentmentDataList(x => x.Scheme).DataType(Shared.FeedbackScheme).Mandatory();
        tab.Decimal(x => x.Price).DataType(Shared.Money);
        tab.Numeric(x => x.Quantity).DataType(DataTypeNames.Quantity).Description("Leave empty for 1");
        tab.TextBox(x => x.ButtonText).DataType(DataTypeNames.DonationButtonText).Mandatory();

        designer.Save();
    }
}
