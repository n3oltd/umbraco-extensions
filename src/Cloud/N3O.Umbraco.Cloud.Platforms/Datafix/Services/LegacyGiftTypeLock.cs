using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using System;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms;

public static class LegacyGiftTypeLock {
    public static string GetHideAliases(ILanguageService languageService, IContent option) {
        var aliases = new[] {
            GivingMigrationConstants.Properties.HideDonation,
            GivingMigrationConstants.Properties.HideRegularGiving
        };

        var set = aliases.Where(x => IsSet(languageService, option, x, [])).ToList();

        return set.Count == 0 ? null : string.Join(", ", set);
    }

    public static GiftType Resolve(ILanguageService languageService,
                                   IContent option,
                                   DonationItem donationItem,
                                   Exception donationItemError,
                                   ICollection<string> problems,
                                   out string problem) {
        problem = null;

        var hideDonation = IsSet(languageService, option, GivingMigrationConstants.Properties.HideDonation, problems);
        var hideRegularGiving = IsSet(languageService,
                                      option,
                                      GivingMigrationConstants.Properties.HideRegularGiving,
                                      problems);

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

        if (donationItemError != null) {
            problem = hiddenAlias + " is set, but its donation item could not be read so the gift type cannot be " +
                      "checked: " + donationItemError.Message;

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

        return giftType;
    }

    private static bool IsSet(ILanguageService languageService,
                              IContent option,
                              string alias,
                              ICollection<string> problems) {
        var value = GivingMigrationContent.GetLegacyValue(languageService,
                                                          option,
                                                          alias,
                                                          GivingMigrationConstants.Properties.LockedGiftType,
                                                          x => x,
                                                          problems);

        return value.TryConvertTo<bool>().Result;
    }
}
