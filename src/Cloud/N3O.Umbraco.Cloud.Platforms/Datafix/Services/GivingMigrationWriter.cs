using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Lookups;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms;

public class GivingMigrationWriter : IGivingMigrationWriter {
    private static readonly string[] VerbatimStateAliases = [
        GivingMigrationConstants.Properties.DonationItem,
        GivingMigrationConstants.Properties.Scheme,
        GivingMigrationConstants.Properties.Dimension1,
        GivingMigrationConstants.Properties.Dimension2,
        GivingMigrationConstants.Properties.Dimension3
    ];

    private static readonly string[] CampaignAliases = [
        GivingMigrationConstants.Properties.HeroImage
    ];

    private readonly IContentEditor _contentEditor;
    private readonly IContentHelper _contentHelper;
    private readonly IContentService _contentService;
    private readonly IContentTypeService _contentTypeService;
    private readonly IDataTypeService _dataTypeService;
    private readonly IEventMessagesFactory _eventMessagesFactory;
    private readonly IJsonSerializer _jsonSerializer;
    private readonly ILanguageService _languageService;
    private readonly ILogger<GivingMigrationWriter> _logger;
    private readonly ILookups _lookups;

    public GivingMigrationWriter(IContentEditor contentEditor,
                                 IContentHelper contentHelper,
                                 IContentService contentService,
                                 IContentTypeService contentTypeService,
                                 IDataTypeService dataTypeService,
                                 IEventMessagesFactory eventMessagesFactory,
                                 IJsonSerializer jsonSerializer,
                                 ILanguageService languageService,
                                 ILogger<GivingMigrationWriter> logger,
                                 ILookups lookups) {
        _contentEditor = contentEditor;
        _contentHelper = contentHelper;
        _contentService = contentService;
        _contentTypeService = contentTypeService;
        _dataTypeService = dataTypeService;
        _eventMessagesFactory = eventMessagesFactory;
        _jsonSerializer = jsonSerializer;
        _languageService = languageService;
        _logger = logger;
        _lookups = lookups;
    }

    public Guid? GetCampaignsContainerId() {
        var containers = GetAllOfAlias(GivingMigrationConstants.Platforms.CampaignsAlias);

        return containers.Count == 1 ? containers[0].Key : null;
    }

    public Guid? EnsureCrossSellsContainerId(out string problem) {
        problem = null;

        var containers = GetAllOfAlias(PlatformsConstants.CrossSells.ContainerAlias);

        if (containers.Count == 1) {
            return containers[0].Key;
        }

        if (containers.Count > 1) {
            problem = "There is more than one cross sells container, so the migration cannot tell which to use";

            return null;
        }

        if (_contentTypeService.Get(PlatformsConstants.CrossSells.ContainerAlias) == null) {
            problem = "The " + PlatformsConstants.CrossSells.ContainerAlias + " content type does not exist on this " +
                      "site, so the container cannot be created";

            return null;
        }

        var roots = GetAllOfAlias(PlatformsConstants.Platforms.Alias);

        if (roots.Count != 1) {
            problem = roots.Count == 0
                          ? "There is no platforms root to create the cross sells container under"
                          : "There is more than one platforms root, so the migration cannot tell which to use";

            return null;
        }

        var publisher = _contentEditor.New("Cross Sells",
                                           roots[0].Key,
                                           PlatformsConstants.CrossSells.ContainerAlias);

        var earlierMessages = CountEventMessages();
        var result = publisher.SaveAndPublish();

        if (!result.Success) {
            problem = "The cross sells container could not be published: " + DescribeResult(result, earlierMessages);

            _logger.LogError("Could not create the cross sells container: {Reason}",
                             DescribeResult(result, earlierMessages));

            return null;
        }

        var created = GetAllOfAlias(PlatformsConstants.CrossSells.ContainerAlias);

        if (created.Count != 1) {
            problem = "The cross sells container was published but could not be read back";

            return null;
        }

        return created[0].Key;
    }

    public GivingMigrationRunItemRes CreateCampaign(GivingMigrationCampaignRes plan,
                                                    Guid containerId,
                                                    GivingPlaceholders placeholders,
                                                    ICollection<GivingMigrationLedgerEntry> ledger) {
        var item = NewItem(plan);
        var campaignId = Guid.NewGuid();

        try {
            var publisher = _contentEditor.New(plan.CampaignName,
                                               containerId,
                                               plan.CampaignContentTypeAlias,
                                               campaignId);

            var missing = CampaignAliases.Where(x => !publisher.HasProperty(x)).ToList();

            if (missing.Count > 0) {
                item.Outcome = GivingMigrationConstants.Outcomes.Failed;
                item.InvalidProperties = missing;
                item.Message = "The campaign content type is missing required properties: " +
                               string.Join(", ", missing);

                return item;
            }

            SetContentPlaceholders(publisher, plan.CampaignName, placeholders, null);

            Set(publisher,
                GivingMigrationConstants.Properties.HeroImage,
                BuildHeroImageJson(plan.CampaignContentTypeAlias, placeholders.HeroImage));

            var earlierMessages = CountEventMessages();
            var result = publisher.SaveAndPublish();

            if (!result.Success) {
                item.Outcome = GivingMigrationConstants.Outcomes.Failed;
                item.InvalidProperties = InvalidProperties(result);
                item.Message = "The campaign could not be published: " + DescribeResult(result, earlierMessages);

                return item;
            }

            ledger.Add(Entry(plan.LegacyFormId,
                             campaignId,
                             GivingMigrationConstants.LedgerKinds.Campaign,
                             plan.CampaignName));

            item.CampaignId = campaignId;
            item.OfferingsCreated = CreateOfferings(plan, campaignId, plan.Offerings, placeholders, item, ledger);

            item.Outcome = item.OfferingsCreated == plan.Offerings.Count()
                               ? GivingMigrationConstants.Outcomes.Created
                               : GivingMigrationConstants.Outcomes.Failed;
        } catch (Exception ex) {
            _logger.LogError(ex,
                             "There was an error migrating legacy form with id {LegacyFormId}",
                             plan.LegacyFormId.ToString());

            item.Outcome = GivingMigrationConstants.Outcomes.Failed;
            item.Message = Describe(ex);
        }

        return item;
    }

    public GivingMigrationRunItemRes CreateCrossSell(GivingMigrationCrossSellRes plan,
                                                     Guid containerId,
                                                     GivingPlaceholders placeholders,
                                                     ICollection<GivingMigrationLedgerEntry> ledger) {
        var item = new GivingMigrationRunItemRes();
        item.LegacyFormId = plan.LegacyUpsellId;
        item.LegacyPath = plan.LegacyPath;
        item.CampaignName = plan.CrossSellName;

        var crossSellId = Guid.NewGuid();

        try {
            var upsell = _contentService.GetById(plan.LegacyUpsellId);

            if (upsell == null) {
                item.Outcome = GivingMigrationConstants.Outcomes.Failed;
                item.Message = "The legacy upsell offer could not be found";

                return item;
            }

            var publisher = _contentEditor.New(plan.CrossSellName,
                                               containerId,
                                               plan.CrossSellContentTypeAlias,
                                               crossSellId);

            var problems = new List<string>();

            var description = GetLegacyValue(upsell,
                                             GivingMigrationConstants.Properties.Description,
                                             GivingMigrationConstants.Properties.Description,
                                             null,
                                             problems);

            SetContentPlaceholders(publisher, plan.CrossSellName, placeholders, description);

            var state = CopyVerbatimState(upsell, publisher, problems);
            var donationItem = GetDonationItem(plan.CrossSellContentTypeAlias, state);

            CopyGiftType(upsell, publisher, GivingMigrationConstants.Properties.GivingType, problems);

            CopySuggestedAmounts(upsell,
                                 publisher,
                                 GivingMigrationConstants.Properties.PriceHandles,
                                 GivingMigrationConstants.Properties.OneTimeSuggestedAmounts,
                                 plan.CrossSellContentTypeAlias,
                                 donationItem,
                                 GivingTypes.Donation,
                                 problems);

            Set(publisher,
                GivingMigrationConstants.Properties.Stage,
                BuildDataListJson(GivingMigrationConstants.Stages.Cart));

            var fixedAmount = GetLegacyDecimal(upsell,
                                               GivingMigrationConstants.Properties.FixedAmount,
                                               GivingMigrationConstants.Properties.Amount,
                                               problems);

            if (fixedAmount.HasValue) {
                CopyFixedAmount(upsell,
                                publisher,
                                fixedAmount.Value,
                                plan.CrossSellContentTypeAlias,
                                donationItem,
                                problems);
            }

            var earlierMessages = CountEventMessages();
            var result = publisher.SaveAndPublish();

            if (!result.Success) {
                item.Outcome = GivingMigrationConstants.Outcomes.Failed;
                item.InvalidProperties = InvalidProperties(result);
                item.Message = "The cross sell could not be published: " + DescribeResult(result, earlierMessages);

                return item;
            }

            ledger.Add(Entry(plan.LegacyUpsellId,
                             crossSellId,
                             GivingMigrationConstants.LedgerKinds.CrossSell,
                             plan.CrossSellName));

            item.CampaignId = crossSellId;
            item.Outcome = GivingMigrationConstants.Outcomes.Created;

            if (problems.Count > 0) {
                item.Message = string.Join("; ", problems);
            }
        } catch (Exception ex) {
            _logger.LogError(ex,
                             "There was an error migrating legacy upsell offer with id {LegacyUpsellId}",
                             plan.LegacyUpsellId.ToString());

            item.Outcome = GivingMigrationConstants.Outcomes.Failed;
            item.Message = Describe(ex);
        }

        return item;
    }

    public GivingMigrationRunItemRes CreateMissingOfferings(GivingMigrationCampaignRes plan,
                                                            IReadOnlyCollection<Guid> migratedOptionIds,
                                                            GivingPlaceholders placeholders,
                                                            ICollection<GivingMigrationLedgerEntry> ledger) {
        var item = NewItem(plan);
        item.CampaignId = plan.TargetCampaignId;

        if (plan.TargetCampaignId == null) {
            item.Outcome = GivingMigrationConstants.Outcomes.NotAttempted;
            item.Message = "The campaign has not been migrated";

            return item;
        }

        var campaign = _contentService.GetById(plan.TargetCampaignId.Value);

        if (campaign == null) {
            item.Outcome = GivingMigrationConstants.Outcomes.Failed;
            item.Message = "The migrated campaign could not be found";

            return item;
        }

        var existingNames = GivingMigrationContent.GetChildren(_contentService, campaign.Id)
                                                  .Select(x => x.Name)
                                                  .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = plan.Offerings
                          .Where(x => !migratedOptionIds.Contains(x.LegacyOptionId))
                          .Where(x => !existingNames.Contains(x.OfferingName))
                          .ToList();

        if (missing.Count == 0) {
            item.Outcome = GivingMigrationConstants.Outcomes.NotAttempted;

            return item;
        }

        try {
            item.OfferingsCreated = CreateOfferings(plan,
                                                    plan.TargetCampaignId.Value,
                                                    missing,
                                                    placeholders,
                                                    item,
                                                    ledger);

            item.Outcome = item.OfferingsCreated == missing.Count
                               ? GivingMigrationConstants.Outcomes.Created
                               : GivingMigrationConstants.Outcomes.Failed;
        } catch (Exception ex) {
            _logger.LogError(ex,
                             "There was an error creating missing offerings for legacy form with id {LegacyFormId}",
                             plan.LegacyFormId.ToString());

            item.Outcome = GivingMigrationConstants.Outcomes.Failed;
            item.Message = Describe(ex);
        }

        return item;
    }

    public GivingMigrationRunItemRes PublishOfferings(GivingMigrationCampaignRes plan) {
        var item = NewItem(plan);
        item.CampaignId = plan.TargetCampaignId;

        if (plan.TargetCampaignId == null) {
            item.Outcome = GivingMigrationConstants.Outcomes.NotAttempted;
            item.Message = "The campaign has not been migrated";

            return item;
        }

        var campaign = _contentService.GetById(plan.TargetCampaignId.Value);

        if (campaign == null) {
            item.Outcome = GivingMigrationConstants.Outcomes.Failed;
            item.Message = "The migrated campaign could not be found";

            return item;
        }

        var published = 0;
        var failures = new List<string>();
        var invalidProperties = new List<string>();

        var offeringTypeIds = GivingMigrationContent.GetOfferingContentTypeIds(_contentTypeService);

        foreach (var child in GivingMigrationContent.GetChildren(_contentService, campaign.Id)
                                                    .Where(x => offeringTypeIds.Contains(x.ContentTypeId))) {
            try {
                var earlierMessages = CountEventMessages();
                var result = _contentEditor.ForExisting(child.Key).SaveAndPublish();

                if (result.Success) {
                    published++;
                } else {
                    invalidProperties.AddRange(InvalidProperties(result).Select(x => child.Name + "." + x));

                    failures.Add(child.Name + ": " + DescribeResult(result, earlierMessages));
                }
            } catch (Exception ex) {
                _logger.LogError(ex,
                                 "There was an error publishing offering with id {OfferingId}",
                                 child.Key.ToString());

                failures.Add(child.Name + ": " + Describe(ex));
            }
        }

        item.OfferingsCreated = published;
        item.InvalidProperties = invalidProperties;
        item.Outcome = failures.Count == 0
                           ? GivingMigrationConstants.Outcomes.Published
                           : GivingMigrationConstants.Outcomes.Failed;

        if (failures.Count > 0) {
            item.Message = string.Join("; ", failures);
        }

        return item;
    }

    private int CreateOfferings(GivingMigrationCampaignRes plan,
                                Guid campaignId,
                                IEnumerable<GivingMigrationOfferingRes> offerings,
                                GivingPlaceholders placeholders,
                                GivingMigrationRunItemRes item,
                                ICollection<GivingMigrationLedgerEntry> ledger) {
        var created = 0;
        var failures = new List<string>();

        foreach (var offering in offerings) {
            if (!offering.OfferingContentTypeAlias.HasValue()) {
                failures.Add(offering.OfferingName + ": no platforms offering type is mapped for " +
                             offering.LegacyOptionAlias);

                continue;
            }

            var offeringId = Guid.NewGuid();

            var publisher = _contentEditor.New(offering.OfferingName,
                                               campaignId,
                                               offering.OfferingContentTypeAlias,
                                               offeringId);

            SetContentPlaceholders(publisher, offering.OfferingName, placeholders, null);
            CopyOfferingState(offering, publisher, failures);

            var earlierMessages = CountEventMessages();
            var result = publisher.SaveUnpublished();

            if (result.Success) {
                created++;

                ledger.Add(Entry(offering.LegacyOptionId,
                                 offeringId,
                                 GivingMigrationConstants.LedgerKinds.Offering,
                                 offering.OfferingName));
            } else {
                failures.Add(offering.OfferingName + ": " + DescribeResult(result, earlierMessages));
            }
        }

        if (failures.Count > 0) {
            item.Message = string.Join("; ", failures);
        }

        return created;
    }

    private void CopyOfferingState(GivingMigrationOfferingRes offering,
                                   IContentPublisher publisher,
                                   ICollection<string> problems) {
        var option = _contentService.GetById(offering.LegacyOptionId);

        if (option == null) {
            problems.Add(offering.OfferingName + ": the legacy donation option no longer exists so its state could " +
                         "not be copied");

            return;
        }

        var state = CopyVerbatimState(option, publisher, problems);
        var donationItem = GetDonationItem(offering.OfferingContentTypeAlias, state);

        CopyGiftType(option, publisher, GivingMigrationConstants.Properties.DefaultGivingType, problems);
        CopyGiftTypeLock(offering, option, publisher, problems);

        CopySuggestedAmounts(option,
                             publisher,
                             GivingMigrationConstants.Properties.DonationPriceHandles,
                             GivingMigrationConstants.Properties.OneTimeSuggestedAmounts,
                             offering.OfferingContentTypeAlias,
                             donationItem,
                             GivingTypes.Donation,
                             problems);

        CopySuggestedAmounts(option,
                             publisher,
                             GivingMigrationConstants.Properties.RegularGivingPriceHandles,
                             GivingMigrationConstants.Properties.RecurringSuggestedAmounts,
                             offering.OfferingContentTypeAlias,
                             donationItem,
                             GivingTypes.RegularGiving,
                             problems);
    }

    private static void CopyFixedAmount(IContent source,
                                        IContentPublisher publisher,
                                        decimal fixedAmount,
                                        string targetContentTypeAlias,
                                        DonationItem donationItem,
                                        ICollection<string> problems) {
        var target = GivingMigrationConstants.Properties.Amount;

        if (!publisher.HasProperty(target)) {
            problems.Add(target + ": " + targetContentTypeAlias + " has no " + target + " property so the legacy " +
                         "fixed amount of " + FormatAmount(fixedAmount) + " was dropped");

            return;
        }

        if (donationItem.HasLockedPrice()) {
            problems.Add(target + ": " + donationItem.Name + " has a locked price so the legacy fixed amount of " +
                         source.Name + " (" + FormatAmount(fixedAmount) + ") was not migrated");

            return;
        }

        Set(publisher, target, fixedAmount);
    }

    private IReadOnlyDictionary<string, string> CopyVerbatimState(IContent source,
                                                                  IContentPublisher publisher,
                                                                  ICollection<string> problems) {
        var state = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var alias in VerbatimStateAliases) {
            if (!publisher.HasProperty(alias)) {
                continue;
            }

            var value = GetLegacyValue(source, alias, alias, x => x, problems);

            if (value.HasValue()) {
                Set(publisher, alias, value);

                state[alias] = value;
            }
        }

        return state;
    }

    private void CopyGiftType(IContent source,
                              IContentPublisher publisher,
                              string sourceAlias,
                              ICollection<string> problems) {
        var target = GivingMigrationConstants.Properties.SuggestedGiftType;

        if (!publisher.HasProperty(target)) {
            return;
        }

        var value = GetLegacyValue(source, sourceAlias, target, x => x, problems);

        if (!value.HasValue()) {
            return;
        }

        var parsed = ParseDataList(value);

        if (parsed.None()) {
            problems.Add(target + ": the legacy " + sourceAlias + " value could not be read so no gift type was set");

            return;
        }

        var giftTypes = parsed.Select(MapGiftType).Where(x => x != null).Distinct().ToList();

        if (giftTypes.Count == 0) {
            problems.Add(target + ": none of the legacy giving types in " + sourceAlias + " map to a platforms gift " +
                         "type, so the offering cannot be published");

            return;
        }

        Set(publisher, target, JsonConvert.SerializeObject(giftTypes));
    }

    private void CopyGiftTypeLock(GivingMigrationOfferingRes offering,
                                  IContent option,
                                  IContentPublisher publisher,
                                  ICollection<string> problems) {
        var giftType = LegacyGiftTypeLock.Resolve(_contentHelper, _lookups, option, out var problem);

        if (problem != null) {
            problems.Add(offering.OfferingName + ": " + problem);
        } else if (giftType != null) {
            Set(publisher, GivingMigrationConstants.Properties.LockedGiftType, BuildDataListJson(giftType.Id));
        }
    }

    private static string Describe(Exception ex) {
        foreach (var inner in Flatten(ex)) {
            if (inner is NullReferenceException &&
                inner.StackTrace?.Contains(nameof(DonationFormStateContent.GetFundDimensionOptions),
                                           StringComparison.Ordinal) == true) {
                return "The allocation could not be mapped because the donation item or scheme lookup returned " +
                       "nothing. Those lookups are served by the cloud, so the usual cause is the site not reaching " +
                       "it with a valid subscription. Original error: " + inner.Message;
            }
        }

        return ex.Message;
    }

    private string DescribeAmounts(string json) {
        var items = GivingMigrationBlocks.ReadContent(_jsonSerializer, json) ??
                    GivingMigrationBlocks.ReadNestedContent(json);

        if (items == null) {
            return json;
        }

        var alias = GivingMigrationConstants.Properties.Amount;
        var amounts = items.Select(x => x.Values.FirstOrDefault(y => y.Alias.EqualsInvariant(alias))?.Value)
                           .Select(x => x == null ? null : Convert.ToString(x, CultureInfo.InvariantCulture));

        return string.Join(", ", amounts.Select(FormatAmount));
    }

    private static string FormatAmount(string value) {
        return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)
                   ? FormatAmount(amount)
                   : value ?? "no amount";
    }

    private static string FormatAmount(decimal amount) {
        return amount.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static IEnumerable<Exception> Flatten(Exception ex) {
        while (ex != null) {
            if (ex is AggregateException aggregate) {
                foreach (var inner in aggregate.Flatten().InnerExceptions.SelectMany(Flatten)) {
                    yield return inner;
                }

                yield break;
            }

            yield return ex;

            ex = ex.InnerException;
        }
    }

    private static string MapGiftType(string givingTypeId) {
        if (givingTypeId.EqualsInvariant(GivingTypes.Donation.Id)) {
            return GiftTypes.OneTime.Id;
        }

        if (givingTypeId.EqualsInvariant(GivingTypes.RegularGiving.Id)) {
            return GiftTypes.Recurring.Id;
        }

        return null;
    }

    private void CopySuggestedAmounts(IContent source,
                                      IContentPublisher publisher,
                                      string sourceAlias,
                                      string targetAlias,
                                      string targetContentTypeAlias,
                                      DonationItem donationItem,
                                      GivingType givingType,
                                      ICollection<string> problems) {
        if (!publisher.HasProperty(targetAlias)) {
            return;
        }

        var refusal = RefuseSuggestedAmounts(donationItem, givingType);
        var value = GetLegacyValue(source, sourceAlias, targetAlias, DescribeAmounts, refusal == null ? problems : []);

        if (!value.HasValue()) {
            return;
        }

        if (refusal != null) {
            var amounts = DescribeAmounts(value);

            if (amounts.HasValue()) {
                problems.Add(targetAlias + ": " + refusal + " so the legacy " + sourceAlias + " of " + source.Name +
                             " (" + amounts + ") were not migrated");
            }

            return;
        }

        var elementType = ResolveBlockElementType(targetContentTypeAlias,
                                                  targetAlias,
                                                  PlatformsConstants.DonationFormState.SuggestedAmount,
                                                  PlatformsConstants.DonationFormState.LegacySuggestedAmount);

        if (elementType == null) {
            _logger.LogWarning("Could not resolve the block element type for {ContentType}.{Property}",
                               targetContentTypeAlias,
                               targetAlias);

            problems.Add(targetAlias + ": the block element type behind " + targetContentTypeAlias +
                         " could not be resolved so the suggested amounts were dropped");

            return;
        }

        var cultures = _contentTypeService.Get(targetContentTypeAlias)?.VariesByCulture() == true
                           ? _languageService.GetAllCultureCodes()
                           : [];

        var rewritten = RewriteBlockList(value, elementType, cultures, out var emptyItems);

        if (!rewritten.HasValue()) {
            problems.Add(targetAlias + ": the legacy " + sourceAlias + " value is not a readable block list so the " +
                         "suggested amounts were dropped");

            return;
        }

        if (emptyItems > 0) {
            problems.Add(targetAlias + ": " + emptyItems + " of the legacy " + sourceAlias + " items had no values " +
                         "so they were dropped");
        }

        Set(publisher, targetAlias, rewritten);
    }

    private string RewriteBlockList(string json,
                                    IContentType elementType,
                                    IReadOnlyCollection<string> cultures,
                                    out int emptyItems) {
        emptyItems = 0;

        var source = GivingMigrationBlocks.ReadContent(_jsonSerializer, json) ??
                     GivingMigrationBlocks.ReadNestedContent(json);

        if (source == null) {
            return null;
        }

        var items = new List<BlockItemData>();

        foreach (var sourceItem in source) {
            if (sourceItem.Values.Count == 0) {
                emptyItems++;

                continue;
            }

            var item = GivingMigrationBlocks.NewItem(elementType);

            foreach (var sourceValue in sourceItem.Values) {
                GivingMigrationBlocks.AddValue(item,
                                               elementType,
                                               sourceValue.Alias,
                                               sourceValue.Value,
                                               sourceValue.Culture,
                                               sourceValue.Segment);
            }

            items.Add(item);
        }

        return GivingMigrationBlocks.Serialize(_jsonSerializer, elementType, items, cultures);
    }

    private IContentType ResolveBlockElementType(string contentTypeAlias,
                                                 string propertyAlias,
                                                 params string[] acceptedAliases) {
        var configuration = GetDataType(contentTypeAlias, propertyAlias)?.ConfigurationAs<BlockListConfiguration>();

        if (configuration?.Blocks == null) {
            return null;
        }

        var allowed = configuration.Blocks
                                   .Select(x => _contentTypeService.Get(x.ContentElementTypeKey))
                                   .Where(x => x != null)
                                   .ToList();

        return acceptedAliases.Select(x => allowed.FirstOrDefault(y => y.Alias.EqualsInvariant(x)))
                              .FirstOrDefault(x => x != null);
    }

    private IDataType GetDataType(string contentTypeAlias, string propertyAlias) {
        var contentType = _contentTypeService.Get(contentTypeAlias);

        var propertyType = contentType?.CompositionPropertyTypes
                                       .FirstOrDefault(x => x.Alias.EqualsInvariant(propertyAlias));

        if (propertyType == null) {
            return null;
        }

        return _dataTypeService.GetAsync(propertyType.DataTypeKey).GetAwaiter().GetResult();
    }

    private DonationItem GetDonationItem(string contentTypeAlias, IReadOnlyDictionary<string, string> state) {
        var alias = GivingMigrationConstants.Properties.DonationItem;

        if (!state.TryGetValue(alias, out var value)) {
            return null;
        }

        try {
            return _contentHelper.GetLookupValue<DonationItem>(_lookups, contentTypeAlias, alias, value);
        } catch (Exception ex) {
            _logger.LogWarning(ex,
                               "Could not resolve the donation item {Value} of {ContentType}",
                               value,
                               contentTypeAlias);

            return null;
        }
    }

    private static string RefuseSuggestedAmounts(DonationItem donationItem, GivingType givingType) {
        if (donationItem == null) {
            return null;
        }

        if (donationItem.HasLockedPrice()) {
            return donationItem.Name + " has a locked price";
        }

        if (!donationItem.AllowedGivingTypes.OrEmpty().Contains(givingType)) {
            return donationItem.Name + " does not allow " + givingType.Name;
        }

        return null;
    }

    private string GetLegacyValue(IContent source,
                                  string alias,
                                  string targetAlias,
                                  Func<string, string> describe,
                                  ICollection<string> problems) {
        var property = source.Properties.FirstOrDefault(x => x.Alias.EqualsInvariant(alias));

        if (property?.PropertyType.VariesByCulture() != true) {
            return source.GetValue<string>(alias);
        }

        var defaultCulture = _languageService.GetDefaultCultureCode();

        var values = GetCulturesDefaultFirst(defaultCulture)
                     .Select(x => (Culture: x, Value: source.GetValue<string>(alias, x)))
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

    private decimal? GetLegacyDecimal(IContent source,
                                      string alias,
                                      string targetAlias,
                                      ICollection<string> problems) {
        var property = source.Properties.FirstOrDefault(x => x.Alias.EqualsInvariant(alias));

        if (property?.PropertyType.VariesByCulture() != true) {
            return source.GetValue<decimal?>(alias);
        }

        var defaultCulture = _languageService.GetDefaultCultureCode();

        var values = GetCulturesDefaultFirst(defaultCulture)
                     .Select(x => (Culture: x, Value: source.GetValue<decimal?>(alias, x)))
                     .Where(x => x.Value.HasValue)
                     .ToList();

        if (values.Count == 0) {
            return null;
        }

        var used = values[0];
        var differing = values.Skip(1).Where(x => x.Value != used.Value).ToList();

        if (!used.Culture.EqualsInvariant(defaultCulture) || differing.Count > 0) {
            problems.Add(targetAlias + ": the legacy " + alias + " of " + source.Name + " varies by culture so the " +
                         used.Culture + " value of " + FormatAmount(used.Value.Value) + " was used");
        }

        return used.Value;
    }

    private IReadOnlyList<string> GetCulturesDefaultFirst(string defaultCulture) {
        return _languageService.GetAllCultureCodes().OrderBy(x => x.EqualsInvariant(defaultCulture) ? 0 : 1).ToList();
    }

    private void SetContentPlaceholders(IContentPublisher publisher,
                                        string name,
                                        GivingPlaceholders placeholders,
                                        string description) {
        Set(publisher,
            GivingMigrationConstants.Properties.Description,
            description.HasValue() ? description : name);

        Set(publisher, GivingMigrationConstants.Properties.Summary, name);
        Set(publisher, GivingMigrationConstants.Properties.Icon, BuildMediaPickerJson(placeholders.Icon.Id));
        Set(publisher, GivingMigrationConstants.Properties.Image, BuildMediaPickerJson(placeholders.Image.Id));
    }

    private static void Set(IContentPublisher publisher, string alias, object value) {
        if (!publisher.HasProperty(alias)) {
            return;
        }

        publisher.Content.Property<RawPropertyBuilder>(alias).Set(value);
    }

    private string BuildHeroImageJson(string contentTypeAlias, GivingPlaceholderMedia media) {
        var definitions = GetDataType(contentTypeAlias, GivingMigrationConstants.Properties.HeroImage)
                          ?.ConfigurationAs<ImageCropperConfiguration>()
                          ?.Crops;

        var value = new ImageCropperValue();
        value.Src = media.Src;
        value.Crops = definitions.OrEmpty().Select(x => BuildCrop(media, x)).ToList();

        return _jsonSerializer.Serialize(value);
    }

    private static ImageCropperValue.ImageCropperCrop BuildCrop(GivingPlaceholderMedia media,
                                                                ImageCropperConfiguration.Crop definition) {
        var crop = new ImageCropperValue.ImageCropperCrop();
        crop.Alias = definition.Alias;
        crop.Width = definition.Width;
        crop.Height = definition.Height;
        crop.Coordinates = ToCoordinates(AutoCrop(media.Width, media.Height, definition.Width, definition.Height),
                                         media.Width,
                                         media.Height);

        return crop;
    }

    private static IReadOnlyList<string> ParseDataList(string json) {
        try {
            return JArray.Parse(json).Select(x => x.ToString()).Where(x => x.HasValue()).ToList();
        } catch (JsonException) {
            return [];
        }
    }

    private static string BuildDataListJson(string value) {
        return JsonConvert.SerializeObject(new[] { value });
    }

    private static (int X, int Y, int Width, int Height) AutoCrop(int imageWidth,
                                                                  int imageHeight,
                                                                  int cropWidth,
                                                                  int cropHeight) {
        var whole = (X: 0, Y: 0, Width: imageWidth, Height: imageHeight);

        if (cropWidth <= 0 || cropHeight <= 0) {
            return whole;
        }

        var aspectRatio = cropWidth / (decimal) cropHeight;

        var candidates = new List<(int X, int Y, int Width, int Height)>();
        candidates.Add((0, 0, imageWidth, (int) (imageWidth / aspectRatio)));
        candidates.Add((0, 0, (int) (imageHeight * aspectRatio), imageHeight));
        candidates.Add(((int) Math.Max(0, (imageWidth - cropWidth) / 2m),
                        (int) Math.Max(0, (imageHeight - cropHeight) / 2m),
                        Math.Min(cropWidth, imageWidth),
                        Math.Min(cropHeight, imageHeight)));

        var crops = candidates.Where(x => x.X + x.Width <= imageWidth && x.Y + x.Height <= imageHeight)
                              .OrderByDescending(x => (long) x.Width * x.Height)
                              .ToList();

        return crops.Count == 0 ? whole : crops[0];
    }

    private static ImageCropperValue.ImageCropperCropCoordinates ToCoordinates(
        (int X, int Y, int Width, int Height) rect,
        int imageWidth,
        int imageHeight) {
        if (imageWidth <= 0 || imageHeight <= 0 || rect.Width <= 0 || rect.Height <= 0) {
            return null;
        }

        var coordinates = new ImageCropperValue.ImageCropperCropCoordinates();
        coordinates.X1 = Fraction(rect.X, imageWidth);
        coordinates.Y1 = Fraction(rect.Y, imageHeight);
        coordinates.X2 = Fraction(imageWidth - (rect.X + rect.Width), imageWidth);
        coordinates.Y2 = Fraction(imageHeight - (rect.Y + rect.Height), imageHeight);

        return coordinates;
    }

    private static decimal Fraction(int part, int whole) {
        return Math.Round(Math.Clamp(part / (decimal) whole, 0m, 1m), 10);
    }

    private static string BuildMediaPickerJson(Guid mediaId) {
        var value = new[] { new { key = Guid.NewGuid(), mediaKey = mediaId } };

        return JsonConvert.SerializeObject(value);
    }

    private IReadOnlyList<IContent> GetAllOfAlias(string contentTypeAlias) {
        return GivingMigrationContent.GetAllOfAlias(_contentService, _contentTypeService, contentTypeAlias)
                                     .Where(x => !x.Trashed)
                                     .ToList();
    }

    private static IReadOnlyList<string> InvalidProperties(PublishResult result) {
        return result.InvalidProperties.OrEmpty().Select(x => x.PropertyType.Alias).ToList();
    }

    private int CountEventMessages() {
        return _eventMessagesFactory.GetOrDefault()?.Count ?? 0;
    }

    private static string DescribeResult<TResultType>(OperationResult<TResultType> result, int earlierMessages)
        where TResultType : struct {
        var messages = result.EventMessages?.GetAll().Skip(earlierMessages).Select(x => x.Message).ToList();

        return messages != null && messages.Count > 0 ? string.Join("; ", messages) : result.Result.ToString();
    }

    private static GivingMigrationLedgerEntry Entry(Guid legacyId, Guid newId, string kind, string name) {
        var entry = new GivingMigrationLedgerEntry();
        entry.LegacyId = legacyId;
        entry.NewId = newId;
        entry.Kind = kind;
        entry.Name = name;

        return entry;
    }

    private static GivingMigrationRunItemRes NewItem(GivingMigrationCampaignRes plan) {
        var item = new GivingMigrationRunItemRes();
        item.LegacyFormId = plan.LegacyFormId;
        item.LegacyPath = plan.LegacyPath;
        item.CampaignName = plan.CampaignName;
        item.OfferingsExpected = plan.ExpectedOfferings;

        return item;
    }
}
