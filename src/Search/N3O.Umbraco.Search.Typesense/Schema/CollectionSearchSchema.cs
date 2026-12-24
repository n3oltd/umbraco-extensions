using N3O.Umbraco.Content;
using N3O.Umbraco.ContentTypes;
using N3O.Umbraco.DataTypes;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Search.Typesense.Content;
using N3O.Umbraco.Search.Typesense.Lookups;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.Contentment.DataEditors;
using SettingsAliases = N3O.Umbraco.Content.AliasHelper<N3O.Umbraco.Search.Typesense.Content.CollectionSearchContent>;
using TagsAliases = N3O.Umbraco.Content.AliasHelper<N3O.Umbraco.Search.Typesense.Content.SearchTagsContent>;

namespace N3O.Umbraco.Search.Typesense;

public class CollectionSearchSchema : IAsyncComponent {
    private const string Folder = "Collection Search";
    private const string ControlDataType = "Collection Search Facet Control";
    private const string FacetsDataType = "Collection Search Facets";
    private const string FacetLabelDataType = "Collection Search Facet Label";
    private const string FieldDataType = "Collection Search Facet Field";
    private const string IndexDataType = "Collection Search Index";
    private const string PageSizeDataType = "Collection Search Page Size";
    private const string PlaceholderDataType = "Collection Search Placeholder";
    private const string RangesDataType = "Collection Search Facet Ranges";
    private const string SortOptionsDataType = "Collection Search Sort Options";
    private const string TagsDataType = "Searchable Tags";
    private const string TextSearchDataType = "Collection Search Text Search";

    private readonly IContentTypeEditor _contentTypes;
    private readonly IDataTypeEditor _dataTypes;
    private readonly IRuntimeState _runtimeState;

    public CollectionSearchSchema(IContentTypeEditor contentTypes, IDataTypeEditor dataTypes,
                                  IRuntimeState runtimeState) {
        _contentTypes = contentTypes;
        _dataTypes = dataTypes;
        _runtimeState = runtimeState;
    }

    public Task InitializeAsync(bool isRestarting, CancellationToken cancellationToken) {
        if (_runtimeState.Level != RuntimeLevel.Run) {
            return Task.CompletedTask;
        }

        EnsurePicker<FacetControlDataSource>(ControlDataType);
        EnsurePicker<SearchFacetFieldDataSource>(FieldDataType);
        EnsurePicker<SearchIndexDataSource>(IndexDataType, allowClear: true);
        EnsureSortOptions();
        EnsureTags();
        EnsureTextSearch();
        EnsureTextBox(FacetLabelDataType, 30);
        EnsureTextBox(PlaceholderDataType, 60);
        EnsurePageSize();

        EnsureRange();
        EnsureBlockList<FacetRangeItemElement>(RangesDataType, null);
        EnsureFacet();
        EnsureFacetTagName();
        EnsureBlockList<FacetItemElement>(FacetsDataType, 6);
        EnsureComposition();
        EnsureTagFilter();
        EnsureTagsComposition();

        return Task.CompletedTask;
    }

    public Task TerminateAsync(bool isRestarting, CancellationToken cancellationToken) => Task.CompletedTask;

    private void EnsureComposition() {
        var alias = SettingsAliases.ContentTypeAlias();

        if (_contentTypes.Find(alias) != null) {
            return;
        }

        var designer = _contentTypes.NewElement("Collection Search", alias);

        designer.WithDeterministicId();
        designer.InFolder(Folder);

        var search = designer.Tab("Search");

        search.ContentmentDataList(SettingsAliases.PropertyAlias(x => x.SearchIndex)).DataType(IndexDataType)
              .Description("Leave empty to use the site's default. Save before choosing facets.");
        search.Toggle(SettingsAliases.PropertyAlias(x => x.EnableTextSearch)).DataType(TextSearchDataType);
        search.TextBox(SettingsAliases.PropertyAlias(x => x.SearchPlaceholder)).DataType(PlaceholderDataType);
        search.BlockList(SettingsAliases.PropertyAlias(x => x.Facets)).DataType(FacetsDataType);
        search.ContentmentDataList(SettingsAliases.PropertyAlias(x => x.SortOptions)).DataType(SortOptionsDataType)
              .Description("The first checked option in this list is the default.");
        search.Numeric(SettingsAliases.PropertyAlias(x => x.PageSizeDesktop)).DataType(PageSizeDataType)
              .Description("Leave empty to use the site's default.");
        search.Numeric(SettingsAliases.PropertyAlias(x => x.PageSizePhone)).DataType(PageSizeDataType)
              .Description("Leave empty to use the site's default.");
        search.TextBox(SettingsAliases.PropertyAlias(x => x.EmptyTitle)).Description("Shown when nothing matches");
        search.Textarea(SettingsAliases.PropertyAlias(x => x.EmptyText));
        search.MultiUrlPicker(SettingsAliases.PropertyAlias(x => x.EmptyLink)).Configure(x => x.Limit(0, 1));

        designer.Save();
    }

    private void EnsureFacet() {
        var alias = AliasHelper<FacetItemElement>.ContentTypeAlias();

        if (_contentTypes.Find(alias) != null) {
            return;
        }

        var designer = _contentTypes.NewElement<FacetItemElement>();

        designer.SetName("Facet");
        designer.WithDeterministicId();
        designer.InFolder(Folder);

        var group = designer.Group("General");

        group.TextBox(x => x.Label).DataType(FacetLabelDataType).Mandatory();
        group.ContentmentDataList(x => x.Field).DataType(FieldDataType).Mandatory()
             .Description("The facet fields of the collection's saved search index");
        group.ContentmentDataList(x => x.Control).DataType(ControlDataType);
        group.BlockList(x => x.Ranges).DataType(RangesDataType).Description("Sortable numeric fields only");

        designer.Save();
    }

    private void EnsureFacetTagName() {
        var alias = AliasHelper<FacetItemElement>.ContentTypeAlias();
        var tagNameAlias = AliasHelper<FacetItemElement>.PropertyAlias(x => x.TagName);
        var existing = _contentTypes.Find(alias);

        if (existing.PropertyTypeExists(tagNameAlias)) {
            return;
        }

        var designer = _contentTypes.ForExisting(alias);

        designer.WithId(existing.Key);

        designer.Group("General")
                .TextBox(tagNameAlias)
                .Description("For the tags field only: the name of the tag whose values visitors choose from");

        designer.Save();
    }

    private void EnsureRange() {
        var alias = AliasHelper<FacetRangeItemElement>.ContentTypeAlias();

        if (_contentTypes.Find(alias) != null) {
            return;
        }

        var designer = _contentTypes.NewElement<FacetRangeItemElement>();

        designer.SetName("Facet Range");
        designer.WithDeterministicId();
        designer.InFolder(Folder);

        var group = designer.Group("General");

        group.TextBox(x => x.Label).Mandatory();
        group.Numeric(x => x.Min);
        group.Numeric(x => x.Max).Description("Not included: the next range starts here");

        designer.Save();
    }

    private void EnsureBlockList<T>(string name, int? max) where T : IUmbracoElement {
        if (_dataTypes.Find(name) == null) {
            var designer = _dataTypes.NewBlockList(name);

            designer.AddBlock(AliasHelper<T>.ContentTypeAlias()).WithLabel("{umbValue: label}");
            designer.Limit(null, max);
            designer.WithDeterministicId(name);
            designer.InFolder(Folder);
            designer.Save();
        }
    }

    private void EnsurePageSize() {
        if (_dataTypes.Find(PageSizeDataType) == null) {
            var designer = _dataTypes.NewNumeric(PageSizeDataType);

            designer.Min(1).Max(24).Step(1);
            designer.WithDeterministicId(PageSizeDataType);
            designer.InFolder(Folder);
            designer.Save();
        }
    }

    private void EnsurePicker<T>(string name, bool allowClear = false) where T : IContentmentDataSource {
        if (_dataTypes.Find(name) == null) {
            var designer = _dataTypes.NewContentmentDataList(name);

            designer.DataSource<T>().Limit(1);

            if (allowClear) {
                designer.AllowClear();
            }

            designer.WithDeterministicId(name);
            designer.InFolder(Folder);
            designer.Save();
        }
    }

    private void EnsureSortOptions() {
        if (_dataTypes.Find(SortOptionsDataType) == null) {
            var designer = _dataTypes.NewContentmentDataList(SortOptionsDataType);

            designer.DataSource<SearchSortOptionDataSource>().UseCheckboxList();
            designer.WithDeterministicId(SortOptionsDataType);
            designer.InFolder(Folder);
            designer.Save();
        }
    }

    private void EnsureTagFilter() {
        var alias = SettingsAliases.ContentTypeAlias();
        var filterTagsAlias = SettingsAliases.PropertyAlias(x => x.FilterTags);
        var existing = _contentTypes.Find(alias);

        if (existing.PropertyTypeExists(filterTagsAlias)) {
            return;
        }

        var designer = _contentTypes.ForExisting(alias);

        designer.WithId(existing.Key);

        var tags = designer.Tab("Search").Group("Tags");

        tags.ContentmentListItems(filterTagsAlias).DataType(TagsDataType)
            .Description("Lists everything with these tags instead of the items picked for this collection. " +
                         "Leave a value empty to match the tag whatever its value.");
        tags.Toggle(SettingsAliases.PropertyAlias(x => x.MatchAllFilterTags))
            .Description("List only items with all of these tags. Otherwise any one of them is enough.");

        designer.Save();
    }

    private void EnsureTags() {
        if (_dataTypes.Find(TagsDataType) == null) {
            var designer = _dataTypes.NewContentmentListItems(TagsDataType);

            designer.WithDeterministicId(TagsDataType);
            designer.InFolder(Folder);
            designer.Save();
        }
    }

    private void EnsureTagsComposition() {
        var alias = TagsAliases.ContentTypeAlias();

        if (_contentTypes.Find(alias) != null) {
            return;
        }

        var designer = _contentTypes.NewElement("Search Tags", alias);

        designer.WithDeterministicId();
        designer.InFolder(Folder);

        designer.Tab("Search")
                .ContentmentListItems(TagsAliases.PropertyAlias(x => x.SearchableTags)).DataType(TagsDataType)
                .Name("Tags")
                .Description("The name is the tag and the value is optional. A name can be used more than once.");

        designer.Save();
    }

    private void EnsureTextBox(string name, int maxChars) {
        if (_dataTypes.Find(name) == null) {
            var designer = _dataTypes.NewTextBox(name);

            designer.MaxChars(maxChars);
            designer.WithDeterministicId(name);
            designer.InFolder(Folder);
            designer.Save();
        }
    }

    private void EnsureTextSearch() {
        if (_dataTypes.Find(TextSearchDataType) == null) {
            var designer = _dataTypes.NewToggle(TextSearchDataType);

            designer.DefaultOn().Labels("Yes", "No");
            designer.WithDeterministicId(TextSearchDataType);
            designer.InFolder(Folder);
            designer.Save();
        }
    }
}
