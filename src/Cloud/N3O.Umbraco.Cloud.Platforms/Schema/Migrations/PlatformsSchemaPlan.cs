using System.Collections.Generic;
using Umbraco.Cms.Infrastructure.Migrations;
using DataTypeNames = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypes;
using Shared = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.SharedDataTypes;
using States = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Migrations;

namespace N3O.Umbraco.Cloud.Platforms;

public class PlatformsSchemaPlan : MigrationPlan {
    public PlatformsSchemaPlan() : base(States.PlanName) {
        // V5 is v17-only. A step ported from main after it needs a path from that step's main
        // state that still runs V5, or a site upgrading from v13 at that state skips it.
        From(string.Empty).To<PlatformsContentTypesMigrationV2>(States.PlatformsContentTypesMigrationV2)
                          .To<PlatformsContentTypesMigrationV3>(States.PlatformsContentTypesMigrationV3)
                          .To<PlatformsContentTypesMigrationV4>(States.PlatformsContentTypesMigrationV4)
                          .To<PlatformsDataTypesMigrationV5>(States.PlatformsDataTypesMigrationV5)
                           .To<PlatformsContentTypesMigrationV6>(States.PlatformsContentTypesMigrationV6)
                           .To<PlatformsContentTypesMigrationV7>(States.PlatformsContentTypesMigrationV7)
                           .To<PlatformsContentTypesMigrationV8>(States.PlatformsContentTypesMigrationV8)
                           .To<PlatformsContentTypesMigrationV9>(States.PlatformsContentTypesMigrationV9);

        // V6 runs again so its data type takes the configuration Contentment 6 reads.
        From(States.MainPlatformsContentTypesMigrationV6)
            .To<PlatformsDataTypesMigrationV5>(States.MainPlatformsDataTypesMigrationV5)
            .To<PlatformsContentTypesMigrationV6>(States.PlatformsContentTypesMigrationV6);

        From(States.MainPlatformsContentTypesMigrationV7)
            .To<PlatformsDataTypesMigrationV5>(States.MainPlatformsDataTypesMigrationV5);
    }

    // A site rolled back to this package is at a later package's state, so there is nothing to run.
    public override void ThrowOnUnknownInitialState(string state) { }

    public static IReadOnlyList<string> RequiredContentTypes => [
        PlatformsConstants.Campaigns.CompositionAlias,
        PlatformsConstants.CrossSells.CompositionAlias,
        PlatformsConstants.DonationFormState.SuggestedAmount,
        PlatformsConstants.Offerings.CompositionAlias,
        PlatformsConstants.Offerings.Fund
    ];

    public static IReadOnlyList<string> RequiredDataTypes => [
        DataTypeNames.ElementEmbedCodeLabel,
        DataTypeNames.FundraiserTag,
        Shared.GiftType,
        DataTypeNames.GiftTypesMultiple,
        DataTypeNames.OfferingsMultiple,
        DataTypeNames.Percentage,
        Shared.Money,
        DataTypeNames.SuggestedAmountTitle
    ];
}
