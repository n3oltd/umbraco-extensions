using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Lookups;
using System.Linq;
using Umbraco.Cms.Core.Models;

namespace N3O.Umbraco.Cloud.Platforms;

public static class LegacyFixedGiftType {
    public static GiftType Resolve(IContentHelper contentHelper,
                                   ILookups lookups,
                                   IContent option,
                                   bool hasTarget,
                                   out string problem) {
        problem = null;

        var hideDonation = option.GetValue<bool>(GivingMigrationConstants.Properties.HideDonation);
        var hideRegularGiving = option.GetValue<bool>(GivingMigrationConstants.Properties.HideRegularGiving);

        if (!hideDonation && !hideRegularGiving) {
            return null;
        }

        if (hideDonation && hideRegularGiving) {
            problem = GivingMigrationConstants.Properties.HideDonation + " and " +
                      GivingMigrationConstants.Properties.HideRegularGiving + " are both set, so no gift type " +
                      "can be fixed";

            return null;
        }

        var hiddenAlias = hideRegularGiving
                              ? GivingMigrationConstants.Properties.HideRegularGiving
                              : GivingMigrationConstants.Properties.HideDonation;

        if (!option.ContentType.Alias.EqualsInvariant(GivingMigrationConstants.Legacy.FundDonationOptionAlias)) {
            problem = hiddenAlias + " is set, but only a fund offering can fix its gift type";

            return null;
        }

        if (!hasTarget) {
            problem = hiddenAlias + " is set, but the fund offering type has no " +
                      GivingMigrationConstants.Properties.FixedGiftType + " property to carry it";

            return null;
        }

        var giftType = hideRegularGiving ? GiftTypes.OneTime : GiftTypes.Recurring;
        var givingType = hideRegularGiving ? GivingTypes.Donation : GivingTypes.RegularGiving;
        var donationItem = GetDonationItem(contentHelper, lookups, option);

        if (donationItem != null && !donationItem.AllowedGivingTypes.OrEmpty().Contains(givingType)) {
            problem = hiddenAlias + " is set, but " + donationItem.Name + " does not allow " + givingType.Name +
                      " so the gift type cannot be fixed to " + giftType.Name;

            return null;
        }

        return giftType;
    }

    private static DonationItem GetDonationItem(IContentHelper contentHelper, ILookups lookups, IContent option) {
        var alias = GivingMigrationConstants.Properties.DonationItem;

        if (!option.HasProperty(alias) || !option.GetValue<string>(alias).HasValue()) {
            return null;
        }

        return contentHelper.GetLookupValue<DonationItem>(lookups, option.ContentType.Alias, option.Properties[alias]);
    }
}
