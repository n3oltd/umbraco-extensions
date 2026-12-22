using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Lookups;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;
using UmbracoSystem = Umbraco.Cms.Core.Constants.System;

namespace N3O.Umbraco.Cloud.Platforms;

public static class GivingMigrationContent {
    private const int PageSize = 200;

    public static IReadOnlyCollection<string> GetLegacyAliases(ILegacyGivingTreeReader reader) {
        var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            GivingMigrationConstants.Legacy.DonationFormAlias,
            GivingMigrationConstants.Legacy.DonationFormFolderAlias,
            GivingMigrationConstants.Legacy.DonationFormsAlias,
            GivingMigrationConstants.Legacy.FeedbackDonationOptionAlias,
            GivingMigrationConstants.Legacy.FundDonationOptionAlias,
            GivingMigrationConstants.Legacy.PriceHandleAlias,
            GivingMigrationConstants.Legacy.SponsorshipDonationOptionAlias,
            GivingMigrationConstants.Legacy.UpsellOfferAlias,
            GivingMigrationConstants.Legacy.UpsellOffersAlias
        };

        foreach (var contentType in reader.GetFormContentTypes()) {
            aliases.Add(contentType.Alias);
        }

        return aliases;
    }

    public static IReadOnlyList<IContent> GetAllOfAlias(IContentService contentService,
                                                        IContentTypeService contentTypeService,
                                                        string contentTypeAlias) {
        var contentType = contentTypeService.Get(contentTypeAlias);

        if (contentType == null) {
            return [];
        }

        return GetAllOfType(contentService, contentType.Id);
    }

    public static IReadOnlyList<IContent> GetAllOfType(IContentService contentService, int contentTypeId) {
        var items = new List<IContent>();
        long page = 0;
        long total;

        do {
            items.AddRange(contentService.GetPagedOfType(contentTypeId, page, PageSize, out total, null));

            page++;
        } while (page * PageSize < total);

        return items;
    }

    public static IEnumerable<IContent> GetAllContent(IContentService contentService, bool includeTrashed) {
        long page = 0;
        long total;

        do {
            foreach (var content in contentService.GetPagedDescendants(UmbracoSystem.Root, page, PageSize, out total)) {
                if (includeTrashed || !content.Trashed) {
                    yield return content;
                }
            }

            page++;
        } while (page * PageSize < total);
    }

    public static IReadOnlyList<IContent> GetDescendants(IContentService contentService, int parentId) {
        var descendants = new List<IContent>();
        long page = 0;
        long total;

        do {
            descendants.AddRange(contentService.GetPagedDescendants(parentId, page, PageSize, out total)
                                               .Where(x => !x.Trashed));

            page++;
        } while (page * PageSize < total);

        return descendants;
    }

    public static IReadOnlyList<IContent> GetChildren(IContentService contentService, int parentId) {
        var children = new List<IContent>();
        long page = 0;
        long total;

        do {
            children.AddRange(contentService.GetPagedChildren(parentId,
                                                              page,
                                                              PageSize,
                                                              out total,
                                                              propertyAliases: null,
                                                              filter: null,
                                                              ordering: null)
                                            .Where(x => !x.Trashed));

            page++;
        } while (page * PageSize < total);

        return children;
    }

    public static IReadOnlyList<int> GetOfferingContentTypeIds(IContentTypeService contentTypeService) {
        var composition = contentTypeService.Get(PlatformsConstants.Offerings.CompositionAlias);

        if (composition == null) {
            return [];
        }

        return contentTypeService.GetComposedOf(composition.Id).Select(x => x.Id).ToList();
    }

    public static DonationItem GetDonationItem(IContentHelper contentHelper,
                                               ILookups lookups,
                                               ILanguageService languageService,
                                               IContent source,
                                               ICollection<string> problems,
                                               out Exception error) {
        error = null;

        var alias = GivingMigrationConstants.Properties.DonationItem;
        var value = GetLegacyValue(languageService, source, alias, alias, x => x, []);

        if (!value.HasValue()) {
            return null;
        }

        DonationItem donationItem;

        try {
            donationItem = contentHelper.GetLookupValue<DonationItem>(lookups, source.ContentType.Alias, alias, value);
        } catch (Exception ex) {
            error = ex;

            problems.Add(alias + ": the donation item " + value + " could not be read so the locked price and " +
                         "giving type checks were skipped: " + ex.Message);

            return null;
        }

        if (donationItem == null) {
            problems.Add(alias + ": the donation item " + value + " could not be resolved so the locked price and " +
                         "giving type checks were skipped");
        }

        return donationItem;
    }

    public static bool IsLegacyFlagSet(ILanguageService languageService,
                                       IContent source,
                                       string alias,
                                       string targetAlias,
                                       ICollection<string> problems) {
        var value = GetLegacyValue(languageService, source, alias, targetAlias, x => x, problems);

        return value.TryConvertTo<bool>().Result;
    }

    public static bool IsLegacyFlagSetInAnyLanguage(ILanguageService languageService, IContent source, string alias) {
        var property = source.Properties.FirstOrDefault(x => x.Alias.EqualsInvariant(alias));

        if (property?.PropertyType.VariesByCulture() != true) {
            return GetInvariantString(source, alias).TryConvertTo<bool>().Result;
        }

        return languageService.GetAllCultureCodes()
                              .Any(x => GetInvariantString(source, alias, x).TryConvertTo<bool>().Result);
    }

    public static string GetLegacyValue(ILanguageService languageService,
                                        IContent source,
                                        string alias,
                                        string targetAlias,
                                        Func<string, string> describe,
                                        ICollection<string> problems) {
        var property = source.Properties.FirstOrDefault(x => x.Alias.EqualsInvariant(alias));

        if (property?.PropertyType.VariesByCulture() != true) {
            return GetInvariantString(source, alias);
        }

        var defaultCulture = languageService.GetDefaultCultureCode();

        var values = GetCulturesDefaultFirst(languageService, defaultCulture)
                     .Select(x => (Culture: x, Value: GetInvariantString(source, alias, x)))
                     .Where(x => x.Value.HasValue() && (describe == null || describe(x.Value).HasValue()))
                     .ToList();

        if (values.Count == 0) {
            return null;
        }

        var used = values[0];

        if (!used.Culture.EqualsInvariant(defaultCulture)) {
            problems.Add(targetAlias + ": the legacy " + alias + " of " + source.Name + " has no " + defaultCulture +
                         " value so the " + used.Culture + " value was used");
        }

        if (describe == null) {
            return used.Value;
        }

        var differing = values.Skip(1)
                              .Where(x => describe(x.Value) != describe(used.Value))
                              .Select(x => x.Culture + " (" + describe(x.Value) + ")")
                              .ToList();

        if (differing.Count > 0) {
            problems.Add(targetAlias + ": the legacy " + alias + " of " + source.Name + " varies by culture and " +
                         targetAlias + " does not, so the " + used.Culture + " value (" + describe(used.Value) +
                         ") was used, not the differing " + string.Join(", ", differing));
        }

        return used.Value;
    }

    private static string GetInvariantString(IContent source, string alias, string culture = null) {
        var value = source.GetValue(alias, culture);

        return value == null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
    }

    private static IReadOnlyList<string> GetCulturesDefaultFirst(ILanguageService languageService,
                                                                 string defaultCulture) {
        return languageService.GetAllCultureCodes()
                              .OrderBy(x => x.EqualsInvariant(defaultCulture) ? 0 : 1)
                              .ToList();
    }
}
