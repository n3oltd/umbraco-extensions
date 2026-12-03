using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Lookups;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using Umbraco.Cms.Core.Models;

namespace N3O.Umbraco.Cloud.Platforms;

public static class LegacyFixedGiftType {
    public static string GetHideAliases(IContent option) {
        var aliases = new[] {
            GivingMigrationConstants.Properties.HideDonation,
            GivingMigrationConstants.Properties.HideRegularGiving
        };

        var set = aliases.Where(x => option.GetValue<bool>(x)).ToList();

        return set.Count == 0 ? null : string.Join(", ", set);
    }

    public static bool HasPriceHandles(IContent option, string alias) {
        var json = option.GetValue<string>(alias);

        if (!json.HasValue()) {
            return false;
        }

        try {
            return JArray.Parse(json).Count > 0;
        } catch (JsonException) {
            return true;
        }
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
                      " so the gift type cannot be fixed to " + giftType.Name;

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
