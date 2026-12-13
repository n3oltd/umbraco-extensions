using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Lookups;
using System;
using System.Linq;
using Umbraco.Cms.Core.Models;

namespace N3O.Umbraco.Cloud.Platforms;

public static class LegacyGiftTypeLock {
    public static string GetHideAliases(IContent option) {
        var aliases = new[] {
            GivingMigrationConstants.Properties.HideDonation,
            GivingMigrationConstants.Properties.HideRegularGiving
        };

        var set = aliases.Where(x => option.GetValue<bool>(x)).ToList();

        return set.Count == 0 ? null : string.Join(", ", set);
    }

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
                      GivingMigrationConstants.Properties.HideRegularGiving + " are both set, so the gift type " +
                      "cannot be locked";

            return null;
        }

        var hiddenAlias = hideRegularGiving
                              ? GivingMigrationConstants.Properties.HideRegularGiving
                              : GivingMigrationConstants.Properties.HideDonation;

        if (!option.ContentType.Alias.EqualsInvariant(GivingMigrationConstants.Legacy.FundDonationOptionAlias)) {
            problem = hiddenAlias + " is set, but only a fund offering can lock its gift type";

            return null;
        }

        var givingType = hideRegularGiving ? GivingTypes.Donation : GivingTypes.RegularGiving;
        var giftType = givingType.ToGiftType();

        var donationItem = GetDonationItem(contentHelper, lookups, option, out var error);

        if (error != null) {
            problem = hiddenAlias + " is set, but its donation item could not be read so the gift type cannot be " +
                      "checked: " + error;

            return null;
        }

        if (donationItem == null) {
            problem = hiddenAlias + " is set, but the option has no donation item that resolves so the gift type " +
                      "cannot be checked";

            return null;
        }

        if (!donationItem.AllowedGivingTypes.OrEmpty().Contains(givingType)) {
            problem = hiddenAlias + " is set, but " + donationItem.Name + " does not allow " + givingType.Name +
                      " so the gift type cannot be locked to " + giftType.Name;

            return null;
        }

        if (!hasTarget) {
            problem = hiddenAlias + " is set, but the fund offering type has no " +
                      GivingMigrationConstants.Properties.LockedGiftType + " property to carry it";

            return null;
        }

        return giftType;
    }

    private static DonationItem GetDonationItem(IContentHelper contentHelper,
                                                ILookups lookups,
                                                IContent option,
                                                out string error) {
        error = null;

        var alias = GivingMigrationConstants.Properties.DonationItem;

        if (!option.HasProperty(alias) || !option.GetValue<string>(alias).HasValue()) {
            return null;
        }

        try {
            return contentHelper.GetLookupValue<DonationItem>(lookups,
                                                              option.ContentType.Alias,
                                                              option.Properties[alias]);
        } catch (Exception ex) {
            error = ex.Message;

            return null;
        }
    }
}
