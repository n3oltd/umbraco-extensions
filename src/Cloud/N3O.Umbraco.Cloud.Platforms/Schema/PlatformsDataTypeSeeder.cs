using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.DataTypes;
using N3O.Umbraco.Extensions;
using System;
using Umbraco.Cms.Core.Services;
using DataTypeKeys = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypeKeys;
using DataTypeNames = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypes;
using Folders = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Folders;
using QurbaniItemDataSource = N3O.Umbraco.Giving.Allocations.Lookups.QurbaniItemDataSource;
using TagKeys = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.TagKeys;
using UmbracoPropertyEditors = Umbraco.Cms.Core.Constants.PropertyEditors;

namespace N3O.Umbraco.Cloud.Platforms;

public class PlatformsDataTypeSeeder : IPlatformsDataTypeSeeder {
    private const string EmbedCodeTemplate = "<label>{{ model.value | escape }}</label>";

    private readonly IDataTypeEditor _dataTypeEditor;
    private readonly IDataTypeService _dataTypeService;
    private readonly ILogger<PlatformsDataTypeSeeder> _logger;

    public PlatformsDataTypeSeeder(IDataTypeEditor dataTypeEditor,
                                   IDataTypeService dataTypeService,
                                   ILogger<PlatformsDataTypeSeeder> logger) {
        _dataTypeEditor = dataTypeEditor;
        _dataTypeService = dataTypeService;
        _logger = logger;
    }

    public void Seed() {
        Seed(DataTypeNames.CampaignsMultiple, SeedCampaigns);
        Seed(DataTypeNames.CampaignsSingle, SeedCampaign);
        Seed(DataTypeNames.DonateButtonAction, SeedDonateButtonAction);
        Seed(DataTypeNames.DonationButtonText, SeedDonationButtonText);
        Seed(DataTypeNames.DonationFormCampaign, SeedDonationFormCampaign, DataTypeKeys.DonationFormCampaign);
        Seed(DataTypeNames.DonationFormOffering, SeedDonationFormOffering, DataTypeKeys.DonationFormOffering);
        Seed(DataTypeNames.ECommerceStage, SeedECommerceStage);
        Seed(DataTypeNames.ElementEmbedCodeLabel, SeedElementEmbedCodeLabel);
        Seed(DataTypeNames.FundraiserTag, SeedFundraiserTag);
        Seed(DataTypeNames.GiftTypesMultiple, SeedGiftTypes);
        Seed(DataTypeNames.OfferingsMultiple, SeedOfferings);
        Seed(DataTypeNames.Percentage, SeedPercentage);
        Seed(DataTypeNames.QurbaniItem, SeedQurbaniItem);
        Seed(DataTypeNames.QurbaniSeasonCategoryPicker, SeedQurbaniSeasonCategoryPicker);
        Seed(DataTypeNames.SuggestedAmountTitle, SeedSuggestedAmountTitle);
        Seed(DataTypeNames.Summary, SeedSummary);
    }

    public void SeedDonationFormList() {
        var existing = PlatformsDataTypes.Find(_dataTypeService,
                                               _dataTypeEditor,
                                               DataTypeKeys.DonationFormList,
                                               DataTypeNames.DonationFormList);

        if (existing != null && !existing.EditorAlias.EqualsInvariant(UmbracoPropertyEditors.Aliases.BlockList)) {
            _logger.LogWarning("Platforms data type {Name} uses editor {EditorAlias} rather than {BlockList}, so it " +
                               "was left as it is. Convert it and its stored values to Block List to use it",
                               existing.Name,
                               existing.EditorAlias,
                               UmbracoPropertyEditors.Aliases.BlockList);

            return;
        }

        Seed(DataTypeNames.DonationFormList, SeedDonationFormBlockList, DataTypeKeys.DonationFormList);
    }

    private void Seed(string name, Action seed, Guid? key = null) {
        if (key.HasValue && _dataTypeService.GetAsync(key.Value).GetAwaiter().GetResult() != null) {
            return;
        }

        if (_dataTypeEditor.Find(name) != null) {
            return;
        }

        try {
            seed();
        } catch (Exception ex) {
            _logger.LogError(ex, "Could not create platforms data type {Name}", name);
        }
    }

    private void SeedCampaign() {
        var designer = _dataTypeEditor.NewContentmentDataList(DataTypeNames.CampaignsSingle);

        designer.DataSource<CampaignDataSource>();
        designer.Limit(1);
        designer.InFolder(Folders.Platforms);
        designer.WithId(DataTypeKeys.CampaignsSingle);

        designer.Save();
    }

    private void SeedCampaigns() {
        var designer = _dataTypeEditor.NewContentmentDataList(DataTypeNames.CampaignsMultiple);

        designer.DataSource<CampaignDataSource>();
        designer.AllowMultiple();
        designer.InFolder(Folders.Platforms);
        designer.WithDeterministicId(DataTypeNames.CampaignsMultiple);

        designer.Save();
    }

    private void SeedDonateButtonAction() {
        var designer = _dataTypeEditor.NewContentmentDataList(DataTypeNames.DonateButtonAction);

        designer.DataSource<DonationButtonActionDataSource>();
        designer.Limit(1);
        designer.InFolder(Folders.Platforms);
        designer.WithDeterministicId(DataTypeNames.DonateButtonAction);

        designer.Save();
    }

    private void SeedDonationButtonText() {
        var designer = _dataTypeEditor.NewTextBox(DataTypeNames.DonationButtonText);

        designer.MaxChars(50);
        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId(DataTypeNames.DonationButtonText);

        designer.Save();
    }

    private void SeedDonationFormBlockList() {
        var designer = _dataTypeEditor.NewBlockList(DataTypeNames.DonationFormList);

        designer.AllowBlocks(PlatformsConstants.DonationFormItems.Campaign,
                             PlatformsConstants.DonationFormItems.Offering);
        designer.Limit(0, 1);
        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithId(DataTypeKeys.DonationFormList);

        designer.Save();
    }

    private void SeedDonationFormCampaign() {
        var designer = _dataTypeEditor.NewContentmentDataList(DataTypeNames.DonationFormCampaign);

        designer.DataSource<DonationFormCampaignElementKindDataSource>();
        designer.Limit(1);
        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithId(DataTypeKeys.DonationFormCampaign);

        designer.Save();
    }

    private void SeedDonationFormOffering() {
        var designer = _dataTypeEditor.NewContentmentDataList(DataTypeNames.DonationFormOffering);

        designer.DataSource<DonationFormOfferingElementKindDataSource>();
        designer.Limit(1);
        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithId(DataTypeKeys.DonationFormOffering);

        designer.Save();
    }

    private void SeedECommerceStage() {
        var designer = _dataTypeEditor.NewContentmentDataList(DataTypeNames.ECommerceStage);

        designer.DataSource<ECommerceStageDataSource>();
        designer.Limit(1);
        designer.InFolder(Folders.Platforms);
        designer.WithDeterministicId(DataTypeNames.ECommerceStage);

        designer.Save();
    }

    private void SeedElementEmbedCodeLabel() {
        var designer = _dataTypeEditor.NewContentmentTemplatedLabel(DataTypeNames.ElementEmbedCodeLabel);

        designer.Template(EmbedCodeTemplate);
        designer.InFolder(Folders.Platforms);
        designer.WithDeterministicId(DataTypeNames.ElementEmbedCodeLabel);

        designer.Save();
    }

    private void SeedFundraiserTag() {
        _dataTypeEditor.SaveTagTextInput(DataTypeNames.FundraiserTag, TagKeys.Fundraiser);
    }

    private void SeedGiftTypes() {
        var designer = _dataTypeEditor.NewContentmentDataList(DataTypeNames.GiftTypesMultiple);

        designer.DataSource<GiftTypeDataSource>();
        designer.AllowMultiple();
        designer.InFolder(Folders.Platforms);
        designer.WithDeterministicId(DataTypeNames.GiftTypesMultiple);

        designer.Save();
    }

    private void SeedOfferings() {
        var designer = _dataTypeEditor.NewContentmentDataList(DataTypeNames.OfferingsMultiple);

        designer.DataSource<OfferingDataSource>();
        designer.AllowMultiple();
        designer.InFolder(Folders.Platforms);
        designer.WithDeterministicId(DataTypeNames.OfferingsMultiple);

        designer.Save();
    }

    private void SeedPercentage() {
        var designer = _dataTypeEditor.NewDecimal(DataTypeNames.Percentage);

        designer.Min(0);
        designer.Max(100);
        designer.Step(0.01m);
        designer.InFolder(Folders.Platforms);
        designer.WithDeterministicId(DataTypeNames.Percentage);

        designer.Save();
    }

    private void SeedQurbaniItem() {
        var designer = _dataTypeEditor.NewContentmentDataList(DataTypeNames.QurbaniItem);

        designer.DataSource<QurbaniItemDataSource>();
        designer.Limit(1);
        designer.InFolder(Folders.Platforms, Folders.Qurbani);
        designer.WithDeterministicId(DataTypeNames.QurbaniItem);

        designer.Save();
    }

    private void SeedQurbaniSeasonCategoryPicker() {
        var designer = _dataTypeEditor.NewMultiNodeTreePicker(DataTypeNames.QurbaniSeasonCategoryPicker);

        designer.AllowContentTypes(PlatformsConstants.Qurbani.Season.Category.Alias);
        designer.Limit(0, 0);
        designer.InFolder(Folders.Platforms, Folders.Qurbani);
        designer.WithDeterministicId(DataTypeNames.QurbaniSeasonCategoryPicker);

        designer.Save();
    }

    private void SeedSuggestedAmountTitle() {
        var designer = _dataTypeEditor.NewTextBox(DataTypeNames.SuggestedAmountTitle);

        designer.MaxChars(50);
        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId(DataTypeNames.SuggestedAmountTitle);

        designer.Save();
    }

    private void SeedSummary() {
        var designer = _dataTypeEditor.NewTextarea(DataTypeNames.Summary);

        designer.MaxChars(200);
        designer.InFolder(Folders.Platforms);
        designer.WithDeterministicId(DataTypeNames.Summary);

        designer.Save();
    }
}
