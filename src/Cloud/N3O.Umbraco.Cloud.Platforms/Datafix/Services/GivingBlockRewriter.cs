using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Extensions;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.DataTypes;
using N3O.Umbraco.Extensions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using BlockKeys = N3O.Umbraco.Cloud.Platforms.GivingMigrationConstants.Blocks;
using JObject = Newtonsoft.Json.Linq.JObject;
using JToken = Newtonsoft.Json.Linq.JToken;
using UmbracoPropertyEditors = Umbraco.Cms.Core.Constants.PropertyEditors;
using UmbracoSecurity = Umbraco.Cms.Core.Constants.Security;
using UmbracoUdi = Umbraco.Cms.Core.Constants.UdiEntityType;

namespace N3O.Umbraco.Cloud.Platforms;

public class GivingBlockRewriter : IGivingBlockRewriter {
    private const string DocumentUdiPrefix = "umb://document/";
    private const string InvariantCulture = "";
    private const string JsonQuote = @"(?:\\*""|\\+u0022)";

    private static readonly Regex AnyDocumentUdi = new("umb://document/([0-9a-fA-F]{32})",
                                                       RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly Dictionary<string, bool> _bindings = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<Guid> _legacyFormIds;
    private HashSet<Guid> _nestedFormIds;

    private readonly IGivingMigrationStore _store;
    private readonly ILegacyGivingTreeReader _reader;
    private readonly IContentService _contentService;
    private readonly IContentTypeService _contentTypeService;
    private readonly IDataTypeEditor _dataTypeEditor;
    private readonly IDataTypeService _dataTypeService;
    private readonly IJsonSerializer _jsonSerializer;
    private readonly PropertyEditorCollection _propertyEditors;
    private readonly ILogger<GivingBlockRewriter> _logger;

    public GivingBlockRewriter(IGivingMigrationStore store,
                               ILegacyGivingTreeReader reader,
                               IContentService contentService,
                               IContentTypeService contentTypeService,
                               IDataTypeEditor dataTypeEditor,
                               IDataTypeService dataTypeService,
                               IJsonSerializer jsonSerializer,
                               PropertyEditorCollection propertyEditors,
                               ILogger<GivingBlockRewriter> logger) {
        _store = store;
        _reader = reader;
        _contentService = contentService;
        _contentTypeService = contentTypeService;
        _dataTypeEditor = dataTypeEditor;
        _dataTypeService = dataTypeService;
        _jsonSerializer = jsonSerializer;
        _propertyEditors = propertyEditors;
        _logger = logger;
    }

    public GivingMigrationRepointRes Repoint(RepointGivingBlocksReq req) {
        var res = new GivingMigrationRepointRes();
        res.Preview = req.Preview;

        var aliases = req.ContentTypeAliases.OrEmpty().Where(x => x.HasValue()).ToList();

        if (aliases.Count == 0) {
            res.Message = "No block content type aliases were supplied";

            return res;
        }

        var propertyAlias = req.PropertyAlias.HasValue()
                                ? req.PropertyAlias
                                : GivingMigrationConstants.Legacy.DonationFormAlias;

        var dataType = FindDonationFormDataType(out var problem);

        if (dataType == null) {
            res.Message = problem;

            return res;
        }

        var items = aliases.Select(x => RepointOne(x, propertyAlias, dataType, req.Preview)).ToList();

        res.Items = items;
        res.Attempted = items.Count;
        res.Repointed = items.Count(x => x.Outcome == GivingMigrationConstants.Outcomes.Rewritten);
        res.Skipped = items.Count(x => x.Outcome == GivingMigrationConstants.Outcomes.Skipped);
        res.Failed = items.Count(x => x.Outcome == GivingMigrationConstants.Outcomes.Failed);

        return res;
    }

    public GivingMigrationRewriteRes Rewrite(RewriteGivingBlocksReq req) {
        var res = new GivingMigrationRewriteRes();
        res.Preview = req.Preview;

        var propertyAliases = req.PropertyAliases.OrEmpty().Where(x => x.HasValue()).ToList();

        if (propertyAliases.Count == 0) {
            propertyAliases.Add(GivingMigrationConstants.Legacy.DonationFormAlias);
        }

        var itemContentType = _contentTypeService.Get(PlatformsConstants.DonationFormItems.Campaign);

        if (itemContentType == null) {
            res.Message = "The donation form item element type does not exist: " +
                          PlatformsConstants.DonationFormItems.Campaign;

            return res;
        }

        var dataType = FindDonationFormDataType(out var problem);

        if (dataType == null) {
            res.Message = problem;

            return res;
        }

        var campaigns = _store.GetLedger()
                              .Where(x => x.Kind == GivingMigrationConstants.LedgerKinds.Campaign)
                              .ToDictionary(x => x.LegacyId, x => x);

        if (campaigns.Count == 0) {
            res.Message = "The migration ledger is empty so no legacy form can be resolved to a campaign";

            return res;
        }

        var items = new List<GivingMigrationRewriteItemRes>();
        var issues = new List<GivingMigrationIssueRes>();

        foreach (var content in GivingMigrationContent.GetAllContent(_contentService, false)) {
            res.PagesScanned++;

            var item = RewriteOne(content,
                                  false,
                                  propertyAliases,
                                  campaigns,
                                  itemContentType,
                                  dataType,
                                  req.Preview,
                                  issues);

            if (item != null) {
                items.Add(item);
            }
        }

        foreach (var blueprint in _contentService.GetBlueprintsForContentTypes()) {
            res.PagesScanned++;

            var item = RewriteOne(blueprint,
                                  true,
                                  propertyAliases,
                                  campaigns,
                                  itemContentType,
                                  dataType,
                                  req.Preview,
                                  issues);

            if (item != null) {
                items.Add(item);
            }
        }

        res.Items = items;
        res.Issues = issues;
        res.PagesMatched = items.Count;
        res.PagesRewritten = items.Count(x => x.Outcome == GivingMigrationConstants.Outcomes.Rewritten);
        res.PagesSkipped = items.Count(x => x.Outcome == GivingMigrationConstants.Outcomes.Skipped);
        res.PagesWithPendingDraft = issues.Count(x => x.Kind == GivingMigrationConstants.IssueKinds.PendingDraft);
        res.Failed = items.Count(x => x.Outcome == GivingMigrationConstants.Outcomes.Failed);
        res.ReferencesFound = items.Sum(x => x.References);
        res.ReferencesRewritten = items.Sum(x => x.Rewritten);
        res.ReferencesUnmapped = issues.Count(x => x.Kind == GivingMigrationConstants.IssueKinds.UnmappedReference);

        return res;
    }

    public IReadOnlyList<GivingMigrationIssueRes> FindReferences(IReadOnlyCollection<Guid> legacyIds) {
        var issues = new List<GivingMigrationIssueRes>();

        if (legacyIds.Count == 0) {
            return issues;
        }

        var propertyAliases = new[] { GivingMigrationConstants.Legacy.DonationFormAlias };
        var dataTypeKey = FindDonationFormDataType(out _)?.Key;

        foreach (var content in GivingMigrationContent.GetAllContent(_contentService, true)) {
            if (legacyIds.Contains(content.Key)) {
                continue;
            }

            FindReferences(content, legacyIds, propertyAliases, dataTypeKey, issues);
        }

        foreach (var blueprint in _contentService.GetBlueprintsForContentTypes()) {
            FindReferences(blueprint, legacyIds, propertyAliases, dataTypeKey, issues);
        }

        return issues;
    }

    private GivingMigrationRepointItemRes RepointOne(string contentTypeAlias,
                                                     string propertyAlias,
                                                     IDataType dataType,
                                                     bool preview) {
        var item = new GivingMigrationRepointItemRes();
        item.ContentTypeAlias = contentTypeAlias;
        item.PropertyAlias = propertyAlias;
        item.ToEditorAlias = dataType.EditorAlias;

        try {
            var contentType = _contentTypeService.Get(contentTypeAlias);

            if (contentType == null) {
                item.Outcome = GivingMigrationConstants.Outcomes.Failed;
                item.Message = "The content type does not exist";

                return item;
            }

            var declaringType = FindDeclaringType(contentType, propertyAlias);

            if (declaringType == null) {
                item.Outcome = GivingMigrationConstants.Outcomes.Failed;
                item.Message = "The content type has no property named " + propertyAlias.Quote();

                return item;
            }

            var property = declaringType.PropertyTypes.First(x => x.Alias.EqualsInvariant(propertyAlias));

            item.FromEditorAlias = property.PropertyEditorAlias;
            item.DeclaringContentTypeAlias = declaringType.Alias;

            if (property.DataTypeKey == dataType.Key) {
                item.Outcome = GivingMigrationConstants.Outcomes.Skipped;
                item.Message = "The property already uses this data type";

                return item;
            }

            if (property.ValueStorageType != dataType.DatabaseType) {
                item.Outcome = GivingMigrationConstants.Outcomes.Failed;
                item.Message = "The property stores " +
                               property.ValueStorageType +
                               " but the data type stores " +
                               dataType.DatabaseType;

                return item;
            }

            if (preview) {
                item.Outcome = GivingMigrationConstants.Outcomes.NotAttempted;

                return item;
            }

            property.DataTypeId = dataType.Id;
            property.DataTypeKey = dataType.Key;
            property.PropertyEditorAlias = dataType.EditorAlias;

            var saved = _contentTypeService.UpdateAsync(declaringType, UmbracoSecurity.SuperUserKey)
                                           .GetAwaiter()
                                           .GetResult();

            if (saved.Success) {
                item.Outcome = GivingMigrationConstants.Outcomes.Rewritten;
            } else {
                item.Outcome = GivingMigrationConstants.Outcomes.Failed;
                item.Message = "The content type could not be saved: " + saved.Result;
            }
        } catch (Exception ex) {
            _logger.LogError(ex,
                             "Could not repoint {ContentTypeAlias}.{PropertyAlias}",
                             contentTypeAlias,
                             propertyAlias);

            item.Outcome = GivingMigrationConstants.Outcomes.Failed;
            item.Message = ex.Message;
        }

        return item;
    }

    private void FindReferences(IContent content,
                                IReadOnlyCollection<Guid> legacyIds,
                                IReadOnlyCollection<string> propertyAliases,
                                Guid? dataTypeKey,
                                ICollection<GivingMigrationIssueRes> issues) {
        foreach (var property in content.Properties) {
            var found = new HashSet<Guid>();
            var repairable = propertyAliases.Contains(property.Alias, true);

            foreach (var value in property.Values) {
                repairable |= HoldsPicker(value.EditedValue as string, propertyAliases);
                repairable |= HoldsPicker(value.PublishedValue as string, propertyAliases);

                Collect(value.EditedValue as string, legacyIds, found);
                Collect(value.PublishedValue as string, legacyIds, found);
            }

            string kind;
            string detail;

            if (content.Trashed) {
                kind = GivingMigrationConstants.IssueKinds.BinnedReference;
                detail = "The content is in the recycle bin, which the rewrite skips, but it can be restored after " +
                         "the purge and would then hold a reference to deleted content. Empty the bin, or restore " +
                         "it and run the rewrite again";
            } else if (repairable &&
                       dataTypeKey.HasValue &&
                       IsRepointed(property, propertyAliases, dataTypeKey.Value)) {
                kind = GivingMigrationConstants.IssueKinds.ResidualReference;
                detail = "The content still references a legacy node that the purge would delete. Run the rewrite " +
                         "to replace it";
            } else if (repairable) {
                kind = GivingMigrationConstants.IssueKinds.ResidualReference;
                detail = "The content still references a legacy node that the purge would delete, but the property " +
                         "holding it is not bound to the donation form picker, so the rewrite cannot replace it " +
                         "yet. Repoint that content type, then run the rewrite";
            } else {
                kind = GivingMigrationConstants.IssueKinds.ResidualReference;
                detail = "The content references a legacy node outside the donation form picker, which the rewrite " +
                         "does not touch, so it has to be cleared by hand";
            }

            foreach (var legacyId in found) {
                issues.Add(Issue(kind,
                                 GivingMigrationConstants.Severities.Blocker,
                                 legacyId,
                                 content,
                                 property.Alias,
                                 detail));
            }
        }
    }

    private static bool HoldsPicker(string value, IReadOnlyCollection<string> propertyAliases) {
        return value.HasValue() &&
               propertyAliases.Any(x => Regex.IsMatch(value,
                                                      JsonQuote + Regex.Escape(x) + JsonQuote,
                                                      RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
    }

    private bool IsRepointed(IProperty property, IReadOnlyCollection<string> propertyAliases, Guid dataTypeKey) {
        if (propertyAliases.Contains(property.Alias, true) && property.PropertyType.DataTypeKey != dataTypeKey) {
            return false;
        }

        return property.Values.All(x => HoldersBound(x.EditedValue as string, propertyAliases, dataTypeKey) &&
                                        HoldersBound(x.PublishedValue as string, propertyAliases, dataTypeKey));
    }

    private bool HoldersBound(string json, IReadOnlyCollection<string> propertyAliases, Guid dataTypeKey) {
        if (!HoldsPicker(json, propertyAliases)) {
            return true;
        }

        JToken token;

        try {
            token = NormaliseBlockLists(ParseJson(json));
        } catch (JsonException) {
            return true;
        }

        foreach (var holder in GetObjects(token)) {
            if (holder[BlockKeys.Values] is not JArray values) {
                continue;
            }

            var holderAlias = ResolveHolderAlias(holder[BlockKeys.ContentTypeKey]?.ToString());

            foreach (var entry in values.OfType<JObject>()) {
                var alias = entry[BlockKeys.Alias]?.ToString();

                if (alias.HasValue() &&
                    propertyAliases.Contains(alias, true) &&
                    Matches(entry[BlockKeys.Value]?.ToString()) &&
                    !IsBound(holderAlias, alias, dataTypeKey)) {
                    return false;
                }
            }
        }

        return GetNestedJson(token).All(x => HoldersBound(x.Value<string>(), propertyAliases, dataTypeKey));
    }

    private static void Collect(string value, IReadOnlyCollection<Guid> legacyIds, ISet<Guid> found) {
        if (!Matches(value)) {
            return;
        }

        foreach (Match match in AnyDocumentUdi.Matches(value)) {
            if (Guid.TryParseExact(match.Groups[1].Value, "N", out var legacyId) && legacyIds.Contains(legacyId)) {
                found.Add(legacyId);
            }
        }
    }

    private GivingMigrationRewriteItemRes RewriteOne(IContent content,
                                                     bool isBlueprint,
                                                     IReadOnlyCollection<string> propertyAliases,
                                                     IReadOnlyDictionary<Guid, GivingMigrationLedgerEntry> campaigns,
                                                     IContentType itemContentType,
                                                     IDataType dataType,
                                                     bool preview,
                                                     ICollection<GivingMigrationIssueRes> issues) {
        var references = 0;
        var rewritten = 0;
        var stranded = 0;
        var changes = new List<PropertyChange>();

        var pendingDraft = HasPendingDraft(content);

        foreach (var property in content.Properties) {
            foreach (var value in property.Values) {
                if (!Supported(content, property.PropertyType, value)) {
                    continue;
                }

                var original = value.EditedValue as string;

                stranded += CountStranded(value.PublishedValue as string, original, campaigns);

                if (!Matches(original)) {
                    continue;
                }

                var result = RewriteValue(original,
                                          property.PropertyType,
                                          propertyAliases,
                                          campaigns,
                                          itemContentType,
                                          dataType,
                                          content,
                                          value.Culture,
                                          issues);

                references += result.References;
                rewritten += result.Rewritten;

                if (result.Rewritten > 0) {
                    changes.Add(new PropertyChange(property.Alias, value.Culture, value.Segment, result.Json));
                }
            }
        }

        if (references == 0 && stranded == 0) {
            return null;
        }

        var item = new GivingMigrationRewriteItemRes();
        item.PageId = content.Id;
        item.PageKey = content.Key;
        item.PageName = content.Name;
        item.IsBlueprint = isBlueprint;
        item.PropertyAlias = string.Join(", ", changes.Select(x => x.Alias).Distinct());
        item.References = references + stranded;
        item.Rewritten = rewritten;

        if (stranded > 0) {
            issues.Add(PublishedOnly(content));

            item.Outcome = GivingMigrationConstants.Outcomes.Skipped;
            item.Message = "The published page references a legacy form that its draft no longer holds, so the " +
                           "rewrite cannot replace it. Publish or discard the draft and run the rewrite again";

            return item;
        }

        if (changes.Count == 0) {
            item.Outcome = GivingMigrationConstants.Outcomes.Skipped;
            item.Message = "No reference could be resolved to a migrated campaign";

            return item;
        }

        if (pendingDraft) {
            issues.Add(PendingDraft(content));

            item.Outcome = GivingMigrationConstants.Outcomes.Skipped;
            item.Message = "The page has unpublished changes, so publishing the rewrite would publish them too. " +
                           "Publish or discard the draft and run the rewrite again";

            return item;
        }

        if (preview) {
            item.Outcome = GivingMigrationConstants.Outcomes.NotAttempted;

            return item;
        }

        try {
            foreach (var change in changes) {
                content.SetValue(change.Alias, change.Json, change.Culture, change.Segment);
            }

            if (isBlueprint) {
                _contentService.SaveBlueprint(content, null);

                item.Outcome = GivingMigrationConstants.Outcomes.Rewritten;
            } else if (content.Published) {
                var cultures = content.ContentType.Variations.HasFlag(ContentVariation.Culture)
                                   ? content.PublishedCultures.ToArray()
                                   : [];

                var published = _contentService.SaveAndPublish(content, cultures);

                if (published.Success) {
                    item.Outcome = GivingMigrationConstants.Outcomes.Rewritten;
                } else {
                    item.Outcome = GivingMigrationConstants.Outcomes.Failed;
                    item.Message = "The page could not be published: " + published.Result;
                }
            } else {
                var saved = _contentService.Save(content);

                if (saved.Success) {
                    item.Outcome = GivingMigrationConstants.Outcomes.Rewritten;
                } else {
                    item.Outcome = GivingMigrationConstants.Outcomes.Failed;
                    item.Message = "The page could not be saved: " + saved.Result;
                }
            }
        } catch (Exception ex) {
            _logger.LogError(ex, "There was an error rewriting blocks on page with id {PageId}", content.Key);

            item.Outcome = GivingMigrationConstants.Outcomes.Failed;
            item.Message = ex.Message;
        }

        return item;
    }

    private bool HasPendingDraft(IContent content) {
        if (!content.Published || !content.Edited) {
            return false;
        }

        if (!content.ContentType.Variations.HasFlag(ContentVariation.Culture)) {
            return true;
        }

        return content.PublishedCultures.Any(content.IsCultureEdited) || content.Properties.Any(HasInvariantEdit);
    }

    private bool HasInvariantEdit(IProperty property) {
        var propertyType = property.PropertyType;

        if (!propertyType.SupportsPublishing || propertyType.Variations.HasFlag(ContentVariation.Culture)) {
            return false;
        }

        foreach (var value in property.Values.Where(x => x.Culture == null)) {
            if (Equals(value.PublishedValue, value.EditedValue)) {
                continue;
            }

            if (!_propertyEditors.TryGet(propertyType.PropertyEditorAlias, out var editor) ||
                !editor.CanMergePartialPropertyValues(propertyType)) {
                return true;
            }

            var cultures = editor.GetChangedCulturesForPartialPropertyValues(value.EditedValue,
                                                                             value.PublishedValue,
                                                                             InvariantCulture)
                                 .ToList();

            if (cultures.Count == 0 || cultures.Contains(InvariantCulture)) {
                return true;
            }
        }

        return false;
    }

    private int CountStranded(string published,
                              string edited,
                              IReadOnlyDictionary<Guid, GivingMigrationLedgerEntry> campaigns) {
        if (!Matches(published)) {
            return 0;
        }

        var held = new HashSet<Guid>();

        if (Matches(edited)) {
            foreach (Match match in AnyDocumentUdi.Matches(edited)) {
                if (Guid.TryParseExact(match.Groups[1].Value, "N", out var id)) {
                    held.Add(id);
                }
            }
        }

        var stranded = new HashSet<Guid>();

        foreach (Match match in AnyDocumentUdi.Matches(published)) {
            if (Guid.TryParseExact(match.Groups[1].Value, "N", out var legacyId) &&
                !held.Contains(legacyId) &&
                (campaigns.ContainsKey(legacyId) || IsLegacyForm(legacyId))) {
                stranded.Add(legacyId);
            }
        }

        return stranded.Count;
    }

    private RewriteResult RewriteValue(string json,
                                       IPropertyType propertyType,
                                       IReadOnlyCollection<string> propertyAliases,
                                       IReadOnlyDictionary<Guid, GivingMigrationLedgerEntry> campaigns,
                                       IContentType itemContentType,
                                       IDataType dataType,
                                       IContent content,
                                       string culture,
                                       ICollection<GivingMigrationIssueRes> issues) {
        var cultures = GetCultures(content, culture);

        JToken token;

        try {
            token = ParseJson(json);
        } catch (JsonException) {
            return RewriteRawValue(json,
                                   propertyType,
                                   propertyAliases,
                                   campaigns,
                                   itemContentType,
                                   dataType,
                                   content,
                                   cultures,
                                   issues);
        }

        var context = new RewriteContext(propertyAliases,
                                         campaigns,
                                         itemContentType,
                                         dataType,
                                         content,
                                         cultures,
                                         issues);

        token = Walk(token, context);

        ReportUnaccounted(json, context);

        return context.Rewritten == 0
                   ? new RewriteResult(context.References, 0, null)
                   : new RewriteResult(context.References, context.Rewritten, token.ToString(Formatting.None));
    }

    private JToken Walk(JToken token, RewriteContext context) {
        token = NormaliseBlockLists(token);

        foreach (var holder in GetObjects(token)) {
            if (holder[BlockKeys.Values] is JArray values) {
                var holderAlias = ResolveHolderAlias(holder[BlockKeys.ContentTypeKey]?.ToString());

                foreach (var entry in values.OfType<JObject>()) {
                    var alias = entry[BlockKeys.Alias]?.ToString();

                    if (alias.HasValue() && context.PropertyAliases.Contains(alias, true)) {
                        RewriteEntry(entry, holderAlias, alias, context);
                    }
                }
            }

            foreach (var property in holder.Properties()) {
                var text = property.Value.ToString();

                if (context.PropertyAliases.Contains(property.Name, true) && Matches(text)) {
                    context.Account(text);
                    context.Issues.Add(Unrecognised(context.Content, property.Name));
                }
            }
        }

        foreach (var nested in GetNestedJson(token)) {
            RewriteNested(nested, context);
        }

        return token;
    }

    private void RewriteEntry(JObject entry, string holderAlias, string alias, RewriteContext context) {
        var text = entry[BlockKeys.Value]?.ToString();

        if (!Matches(text)) {
            return;
        }

        context.Account(text);

        if (!IsBound(holderAlias, alias, context.DataType.Key)) {
            context.Issues.Add(NotRepointed(context.Content, holderAlias, alias));

            return;
        }

        if (entry[BlockKeys.Value] is not JValue { Type: JTokenType.String } ||
            !TryParseDocument(text, out var legacyId)) {
            context.Issues.Add(Unrecognised(context.Content, alias));

            return;
        }

        context.References++;

        if (HasNestedForms(legacyId)) {
            context.Issues.Add(Ambiguous(context.Content, alias, legacyId));

            return;
        }

        if (!context.Campaigns.TryGetValue(legacyId, out var campaign)) {
            context.Issues.Add(Issue(GivingMigrationConstants.IssueKinds.UnmappedReference,
                                     GivingMigrationConstants.Severities.Blocker,
                                     legacyId,
                                     context.Content,
                                     alias,
                                     "The legacy form is not in the migration ledger so the reference was left as " +
                                     "it is"));

            return;
        }

        var culture = entry[BlockKeys.Culture]?.ToString();

        var cultures = culture.HasValue() && context.Cultures.HasAny()
                           ? (IReadOnlyCollection<string>) [culture]
                           : context.Cultures;

        entry[BlockKeys.EditorAlias] = context.DataType.EditorAlias;
        entry[BlockKeys.Value] = BuildDonationFormValue(context.ItemContentType, campaign, cultures);

        context.Rewritten++;
    }

    private void RewriteNested(JValue value, RewriteContext context) {
        JToken nested;

        try {
            nested = ParseJson(value.Value<string>());
        } catch (JsonException) {
            return;
        }

        var rewritten = context.Rewritten;

        nested = Walk(nested, context);

        if (context.Rewritten > rewritten) {
            value.Value = nested.ToString(Formatting.None);
        }
    }

    private JToken NormaliseBlockLists(JToken token) {
        token = NormaliseBlockList(token);

        if (token is JContainer container) {
            foreach (var child in container.Children().ToList()) {
                var normalised = NormaliseBlockLists(child);

                if (!ReferenceEquals(normalised, child)) {
                    child.Replace(normalised);
                }
            }
        }

        return token;
    }

    private JToken NormaliseBlockList(JToken token) {
        if (token is not JObject root ||
            root[BlockKeys.Layout] is not JObject layout ||
            layout[UmbracoPropertyEditors.Aliases.BlockList] == null ||
            root[BlockKeys.ContentData] is not JArray contentData ||
            contentData.OfType<JObject>().All(x => x[BlockKeys.Values] is JArray)) {
            return token;
        }

        var json = root.ToString(Formatting.None);

        if (!Matches(json)) {
            return token;
        }

        var blockValue = GivingMigrationBlocks.Normalise(_jsonSerializer, json);

        return blockValue == null ? token : ParseJson(_jsonSerializer.Serialize(blockValue));
    }

    private void ReportUnaccounted(string json, RewriteContext context) {
        foreach (Match match in AnyDocumentUdi.Matches(json)) {
            if (!Guid.TryParseExact(match.Groups[1].Value, "N", out var legacyId)) {
                continue;
            }

            if (!context.Campaigns.ContainsKey(legacyId) && !IsLegacyForm(legacyId)) {
                continue;
            }

            if (context.Accounted.Add(legacyId)) {
                context.Issues.Add(Issue(GivingMigrationConstants.IssueKinds.UnrecognisedReference,
                                         GivingMigrationConstants.Severities.Blocker,
                                         legacyId,
                                         context.Content,
                                         null,
                                         "The value references a legacy form outside any donation form picker the " +
                                         "rewriter can read, so it was left as it is"));
            }
        }
    }

    private static IReadOnlyList<JValue> GetNestedJson(JToken token) {
        if (token is not JContainer container) {
            return [];
        }

        return container.Descendants()
                        .OfType<JValue>()
                        .Where(x => x.Type == JTokenType.String && IsNestedJson(x.Value<string>()))
                        .ToList();
    }

    private static bool IsNestedJson(string value) {
        if (!Matches(value)) {
            return false;
        }

        var trimmed = value.TrimStart();

        return trimmed.StartsWith('{') || trimmed.StartsWith('[');
    }

    private static JToken ParseJson(string json) {
        using (var reader = new JsonTextReader(new StringReader(json))) {
            reader.DateParseHandling = DateParseHandling.None;
            reader.FloatParseHandling = FloatParseHandling.Decimal;

            var token = JToken.ReadFrom(reader);

            if (reader.Read()) {
                throw new JsonReaderException("Additional text found after the JSON value");
            }

            return token;
        }
    }

    private string BuildDonationFormValue(IContentType itemContentType,
                                          GivingMigrationLedgerEntry campaign,
                                          IReadOnlyCollection<string> cultures) {
        var elementId = ElementKind.DonationFormCampaign.ToEnumString() + "/" + campaign.NewId.ToString("D");

        var item = GivingMigrationBlocks.NewItem(itemContentType);

        GivingMigrationBlocks.AddValue(item,
                                       itemContentType,
                                       PlatformsConstants.DonationFormItems.Properties.Campaign,
                                       JsonConvert.SerializeObject(new[] { elementId }));

        return GivingMigrationBlocks.Serialize(_jsonSerializer, itemContentType, [item], cultures);
    }

    private IDataType FindDonationFormDataType(out string problem) {
        var dataType = GivingMigrationDataTypes.FindDonationFormList(_dataTypeService, _dataTypeEditor);

        problem = GivingMigrationDataTypes.CheckDonationFormList(dataType, _contentTypeService);

        return problem == null ? dataType : null;
    }

    private static IReadOnlyList<JObject> GetObjects(JToken token) {
        var objects = new List<JObject>();

        if (token is JObject root) {
            objects.Add(root);
        }

        if (token is JContainer container) {
            objects.AddRange(container.Descendants().OfType<JObject>());
        }

        return objects;
    }

    private RewriteResult RewriteRawValue(string value,
                                          IPropertyType propertyType,
                                          IReadOnlyCollection<string> propertyAliases,
                                          IReadOnlyDictionary<Guid, GivingMigrationLedgerEntry> campaigns,
                                          IContentType itemContentType,
                                          IDataType dataType,
                                          IContent content,
                                          IReadOnlyCollection<string> cultures,
                                          ICollection<GivingMigrationIssueRes> issues) {
        var propertyAlias = propertyType.Alias;

        if (!propertyAliases.Contains(propertyAlias, true)) {
            return RewriteResult.None;
        }

        if (propertyType.DataTypeKey != dataType.Key) {
            issues.Add(NotRepointed(content, content.ContentType.Alias, propertyAlias));

            return RewriteResult.None;
        }

        if (!TryParseDocument(value.Trim(), out var legacyId)) {
            issues.Add(Unrecognised(content, propertyAlias));

            return RewriteResult.None;
        }

        if (HasNestedForms(legacyId)) {
            issues.Add(Ambiguous(content, propertyAlias, legacyId));

            return new RewriteResult(1, 0, null);
        }

        if (!campaigns.TryGetValue(legacyId, out var campaign)) {
            issues.Add(Issue(GivingMigrationConstants.IssueKinds.UnmappedReference,
                             GivingMigrationConstants.Severities.Blocker,
                             legacyId,
                             content,
                             propertyAlias,
                             "The legacy form is not in the migration ledger so the reference was left as it is"));

            return new RewriteResult(1, 0, null);
        }

        return new RewriteResult(1, 1, BuildDonationFormValue(itemContentType, campaign, cultures));
    }

    private static IReadOnlyCollection<string> GetCultures(IContent content, string culture) {
        if (!content.ContentType.Variations.HasFlag(ContentVariation.Culture)) {
            return [];
        }

        return culture.HasValue() ? [culture] : content.AvailableCultures.ToList();
    }

    private static bool Supported(IContent content, IPropertyType propertyType, IPropertyValue value) {
        var variations = content.ContentType.Variations & propertyType.Variations;

        if (value.Culture.HasValue() && !variations.HasFlag(ContentVariation.Culture)) {
            return false;
        }

        return !value.Segment.HasValue() || variations.HasFlag(ContentVariation.Segment);
    }

    private bool IsBound(string contentTypeAlias, string propertyAlias, Guid dataTypeKey) {
        if (!contentTypeAlias.HasValue()) {
            return false;
        }

        var cacheKey = contentTypeAlias + "/" + propertyAlias;

        if (_bindings.TryGetValue(cacheKey, out var bound)) {
            return bound;
        }

        var contentType = _contentTypeService.Get(contentTypeAlias);

        var property = contentType?.CompositionPropertyTypes
                                   .FirstOrDefault(x => x.Alias.EqualsInvariant(propertyAlias));

        bound = property != null && property.DataTypeKey == dataTypeKey;

        _bindings[cacheKey] = bound;

        return bound;
    }

    private string ResolveHolderAlias(string contentTypeKey) {
        if (!Guid.TryParse(contentTypeKey, out var key)) {
            return null;
        }

        return _contentTypeService.Get(key)?.Alias;
    }

    private IContentType FindDeclaringType(IContentType contentType, string propertyAlias) {
        if (contentType.PropertyTypes.Any(x => x.Alias.EqualsInvariant(propertyAlias))) {
            return contentType;
        }

        foreach (var composition in contentType.ContentTypeComposition) {
            var composed = _contentTypeService.Get(composition.Alias);

            if (composed == null) {
                continue;
            }

            var declaring = FindDeclaringType(composed, propertyAlias);

            if (declaring != null) {
                return declaring;
            }
        }

        return null;
    }

    private static bool TryParseDocument(string value, out Guid key) {
        key = Guid.Empty;

        if (!UdiParser.TryParse(value, out GuidUdi udi) || !udi.EntityType.EqualsInvariant(UmbracoUdi.Document)) {
            return false;
        }

        key = udi.Guid;

        return true;
    }

    private static bool Matches(string value) {
        return value.HasValue() && value.IndexOf(DocumentUdiPrefix, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private bool IsLegacyForm(Guid legacyId) {
        _legacyFormIds ??= _reader.GetForms().Select(x => x.Content.Key).ToHashSet();

        return _legacyFormIds.Contains(legacyId);
    }

    private bool HasNestedForms(Guid legacyId) {
        _nestedFormIds ??= _reader.GetForms()
                                  .Where(x => x.NestedForms.Count > 0)
                                  .Select(x => x.Content.Key)
                                  .ToHashSet();

        return _nestedFormIds.Contains(legacyId);
    }

    private static GivingMigrationIssueRes Ambiguous(IContent content, string propertyAlias, Guid legacyId) {
        return Issue(GivingMigrationConstants.IssueKinds.AmbiguousReference,
                     GivingMigrationConstants.Severities.Blocker,
                     legacyId,
                     content,
                     propertyAlias,
                     "The legacy form contains nested forms, so it migrated to more than one campaign and the " +
                     "picker holds only one. The reference was left as it is and has to be pointed at the right " +
                     "campaign by hand");
    }

    private static GivingMigrationIssueRes NotRepointed(IContent content,
                                                        string contentTypeAlias,
                                                        string propertyAlias) {
        return Issue(GivingMigrationConstants.IssueKinds.NotRepointed,
                     GivingMigrationConstants.Severities.Blocker,
                     null,
                     content,
                     propertyAlias,
                     "The property on " +
                     (contentTypeAlias.HasValue() ? contentTypeAlias : "an unidentified element type").Quote() +
                     " is not bound to the donation form picker, so the reference was left as it is. Repoint that " +
                     "content type and run the rewrite again");
    }

    private static GivingMigrationIssueRes PendingDraft(IContent content) {
        return Issue(GivingMigrationConstants.IssueKinds.PendingDraft,
                     GivingMigrationConstants.Severities.Blocker,
                     null,
                     content,
                     null,
                     "The page has unpublished changes, so publishing the rewrite would publish them too. Publish " +
                     "or discard the draft and run the rewrite again");
    }

    private static GivingMigrationIssueRes PublishedOnly(IContent content) {
        return Issue(GivingMigrationConstants.IssueKinds.PendingDraft,
                     GivingMigrationConstants.Severities.Blocker,
                     null,
                     content,
                     null,
                     "The published page references a legacy form that its draft no longer holds, so the rewrite " +
                     "cannot replace it. Publish or discard the draft and run the rewrite again");
    }

    private static GivingMigrationIssueRes Unrecognised(IContent content, string propertyAlias) {
        return Issue(GivingMigrationConstants.IssueKinds.UnrecognisedReference,
                     GivingMigrationConstants.Severities.Blocker,
                     null,
                     content,
                     propertyAlias,
                     "The picker holds a document reference in a shape the rewriter does not recognise, such as a " +
                     "multiple item value, so it was left as it is");
    }

    private static GivingMigrationIssueRes Issue(string kind,
                                                 string severity,
                                                 Guid? legacyId,
                                                 IContent page,
                                                 string propertyAlias,
                                                 string detail) {
        var res = new GivingMigrationIssueRes();
        res.Kind = kind;
        res.Severity = severity;
        res.LegacyId = legacyId;
        res.PageKey = page.Key;
        res.PageName = page.Name;
        res.PagePath = page.Path;
        res.PropertyAlias = propertyAlias;
        res.Detail = detail;

        return res;
    }

    private class PropertyChange {
        public PropertyChange(string alias, string culture, string segment, string json) {
            Alias = alias;
            Culture = culture;
            Segment = segment;
            Json = json;
        }

        public string Alias { get; }
        public string Culture { get; }
        public string Segment { get; }
        public string Json { get; }
    }

    private class RewriteContext {
        public RewriteContext(IReadOnlyCollection<string> propertyAliases,
                              IReadOnlyDictionary<Guid, GivingMigrationLedgerEntry> campaigns,
                              IContentType itemContentType,
                              IDataType dataType,
                              IContent content,
                              IReadOnlyCollection<string> cultures,
                              ICollection<GivingMigrationIssueRes> issues) {
            PropertyAliases = propertyAliases;
            Campaigns = campaigns;
            ItemContentType = itemContentType;
            DataType = dataType;
            Content = content;
            Cultures = cultures;
            Issues = issues;
        }

        public IReadOnlyCollection<string> PropertyAliases { get; }
        public IReadOnlyDictionary<Guid, GivingMigrationLedgerEntry> Campaigns { get; }
        public IContentType ItemContentType { get; }
        public IDataType DataType { get; }
        public IContent Content { get; }
        public IReadOnlyCollection<string> Cultures { get; }
        public ICollection<GivingMigrationIssueRes> Issues { get; }
        public HashSet<Guid> Accounted { get; } = [];
        public int References { get; set; }
        public int Rewritten { get; set; }

        public void Account(string value) {
            foreach (Match match in AnyDocumentUdi.Matches(value)) {
                if (Guid.TryParseExact(match.Groups[1].Value, "N", out var legacyId)) {
                    Accounted.Add(legacyId);
                }
            }
        }
    }

    private class RewriteResult {
        public static readonly RewriteResult None = new(0, 0, null);

        public RewriteResult(int references, int rewritten, string json) {
            References = references;
            Rewritten = rewritten;
            Json = json;
        }

        public int References { get; }
        public int Rewritten { get; }
        public string Json { get; }
    }
}
