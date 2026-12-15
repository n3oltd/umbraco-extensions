using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.ContentTypes;
using N3O.Umbraco.Extensions;
using System;
using System.Linq.Expressions;
using DataTypeKeys = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypeKeys;
using DataTypeNames = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypes;
using Folders = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Folders;
using Groups = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.Groups;
using Shared = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.SharedDataTypes;

namespace N3O.Umbraco.Cloud.Platforms;

public partial class PlatformsContentTypeSeeder {
    private static string Of<T, TProperty>(Expression<Func<T, TProperty>> expression) {
        return AliasHelper<T>.PropertyAlias(expression);
    }

    private void EnsureAllowedOfferingsDataType() {
        if (HasDataType(DataTypeNames.AllowedOfferings)) {
            return;
        }

        var designer = _dataTypeEditor.NewBlockList(DataTypeNames.AllowedOfferings);

        designer.AddBlock(PlatformsConstants.CrowdfundingCampaigns.CrowdfundingCampaign.AllowedOffering.Alias);
        designer.InFolder(Folders.Platforms, Folders.CrowdfundingCampaigns);
        designer.WithDeterministicId(DataTypeNames.AllowedOfferings);

        designer.Save();
    }

    private void EnsureSuggestedAmountsDataType() {
        if (HasDataType(DataTypeNames.SuggestedAmounts)) {
            return;
        }

        var designer = _dataTypeEditor.NewBlockList(DataTypeNames.SuggestedAmounts);

        designer.AddBlock(PlatformsConstants.DonationFormState.SuggestedAmount);
        designer.Limit(0, 3);
        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId(DataTypeNames.SuggestedAmounts);

        designer.Save();
    }

    private void SeedAllowedOffering() {
        EnsureSuggestedAmountsDataType();

        var designer = _contentTypeEditor.NewElement<CrowdfundingCampaignAllowedOfferingElement>();

        designer.SetName("Allowed Offering");
        designer.InFolder(Folders.Platforms, Folders.CrowdfundingCampaigns);
        designer.WithDeterministicId();
        designer.SetIcon("icon-donate color-black");

        var general = designer.Group(Groups.General);

        general.ContentmentDataList(x => x.Offering).DataType(DataTypeNames.OfferingsSingle).Mandatory();
        general.BlockList(x => x.SuggestedAmounts).DataType(DataTypeNames.SuggestedAmounts);

        designer.Save();

        EnsureAllowedOfferingsDataType();
    }

    private void SeedCampaignDonationFormItem() {
        var designer = _contentTypeEditor.NewElement("Platforms Donation Form Item (Campaign)",
                                                     PlatformsConstants.DonationFormItems.Campaign);

        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();
        designer.SetIcon("icon-categories color-black");
        designer.AddComposition(PlatformsConstants.DonationFormItems.CompositionAlias);

        designer.Group(Groups.General)
                .ContentmentDataList(PlatformsConstants.DonationFormItems.Properties.Campaign)
                .DataType(FindDataTypeKey(DataTypeKeys.DonationFormCampaign, DataTypeNames.DonationFormCampaign))
                .Mandatory();

        designer.Save();
    }

    private void SeedDonationFormContent() {
        var designer = _contentTypeEditor.NewElement("Donation Form Content",
                                                     PlatformsConstants.DonationFormContent.CompositionAlias);

        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();

        var general = designer.Group(Groups.General);

        general.MediaPicker(Of((DonationFormContentContent x) => x.Image))
               .DataType(Shared.ImageMediaPicker)
               .Mandatory();

        general.MediaPicker(Of((DonationFormContentContent x) => x.Icon))
               .DataType(Shared.IconMediaPicker)
               .Mandatory();

        general.Markdown(Of((DonationFormContentContent x) => x.Description))
               .DataType(Shared.Markdown)
               .Mandatory();

        general.Textarea(Of((DonationFormContentContent x) => x.Summary))
               .DataType(DataTypeNames.Summary)
               .Mandatory();

        designer.Save();
    }

    private void SeedDonationFormItem() {
        var designer = _contentTypeEditor.NewElement("Platforms Donation Form Item",
                                                     PlatformsConstants.DonationFormItems.CompositionAlias);

        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();
        designer.SetIcon("icon-donate color-black");

        designer.Save();
    }

    private void SeedDonationFormState() {
        var designer = _contentTypeEditor.NewElement("Donation Form State",
                                                     PlatformsConstants.DonationFormState.CompositionAlias);

        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();

        designer.Group(Groups.Suggestions)
                .ContentmentDataList(Of((DonationFormStateContent x) => x.SuggestedGiftType))
                .DataType(Shared.GiftType);

        var options = designer.Group(Groups.Options);

        options.TextBox(Of((DonationFormStateContent x) => x.NotesLabel)).DataType(Shared.TextBox);
        options.ContentmentDataList(Of((DonationFormStateContent x) => x.Dimension1)).DataType(Shared.FundDimension1);
        options.ContentmentDataList(Of((DonationFormStateContent x) => x.Dimension2)).DataType(Shared.FundDimension2);
        options.ContentmentDataList(Of((DonationFormStateContent x) => x.Dimension3)).DataType(Shared.FundDimension3);

        if (HasDataType(Shared.FundDimension4)) {
            options.ContentmentDataList(Of((DonationFormStateContent x) => x.Dimension4))
                   .DataType(Shared.FundDimension4);
        }

        options.Textarea(Of((DonationFormStateContent x) => x.CustomFormState)).DataType(Shared.Textarea);

        designer.Save();
    }

    private void SeedFeedbackDonationFormState() {
        var designer = _contentTypeEditor.NewElement("Feedback Donation Form State",
                                                     PlatformsConstants.DonationFormState.Feedback);

        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();

        designer.Group(Groups.General)
                .ContentmentDataList(Of((FeedbackDonationFormStateContent x) => x.Scheme))
                .DataType(Shared.FeedbackScheme)
                .Mandatory();

        designer.Save();
    }

    private void SeedFundDonationFormState() {
        EnsureSuggestedAmountsDataType();

        var designer = _contentTypeEditor.NewElement("Fund Donation Form State",
                                                     PlatformsConstants.DonationFormState.Fund);

        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();

        designer.Group(Groups.General)
                .ContentmentDataList(Of((FundDonationFormStateContent x) => x.DonationItem))
                .DataType(Shared.DonationItem)
                .Mandatory();

        var suggestions = designer.Group(Groups.Suggestions);

        suggestions.BlockList(Of((FundDonationFormStateContent x) => x.OneTimeSuggestedAmounts))
                   .DataType(DataTypeNames.SuggestedAmounts);

        suggestions.BlockList(Of((FundDonationFormStateContent x) => x.RecurringSuggestedAmounts))
                   .DataType(DataTypeNames.SuggestedAmounts);

        designer.Save();
    }

    private void SeedOfferingDonationFormItem() {
        var designer = _contentTypeEditor.NewElement("Platforms Donation Form Item (Offering)",
                                                     PlatformsConstants.DonationFormItems.Offering);

        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();
        designer.SetIcon("icon-donate color-black");
        designer.AddComposition(PlatformsConstants.DonationFormItems.CompositionAlias);

        designer.Group(Groups.General)
                .ContentmentDataList(PlatformsConstants.DonationFormItems.Properties.Offering)
                .DataType(FindDataTypeKey(DataTypeKeys.DonationFormOffering, DataTypeNames.DonationFormOffering))
                .Mandatory();

        designer.Save();
    }

    private void SeedQurbaniDonationFormState() {
        var designer = _contentTypeEditor.NewElement("Qurbani Donation Form State",
                                                     PlatformsConstants.DonationFormState.Qurbani);

        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();

        var general = designer.Group(Groups.General);

        general.ContentmentDataList(Of((QurbaniDonationFormStateContent x) => x.QurbaniItem))
               .DataType(DataTypeNames.QurbaniItem)
               .Mandatory();

        general.MultiNodeTreePicker(Of((QurbaniDonationFormStateContent x) => x.Categories))
               .DataType(DataTypeNames.QurbaniSeasonCategoryPicker)
               .Mandatory();

        designer.Save();
    }

    private void SeedSponsorshipDonationFormState() {
        var designer = _contentTypeEditor.NewElement("Sponsorship Donation Form State",
                                                     PlatformsConstants.DonationFormState.Sponsorship);

        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();

        designer.Group(Groups.General)
                .ContentmentDataList(Of((SponsorshipDonationFormStateContent x) => x.Scheme))
                .DataType(Shared.SponsorshipScheme)
                .Mandatory();

        designer.Save();
    }

    private void SeedSuggestedAmount() {
        var designer = _contentTypeEditor.NewElement<DonationFormStateSuggestedAmountElement>();

        designer.SetName("Suggested Amount");
        designer.InFolder(Folders.Platforms, Folders.DonationForms);
        designer.WithDeterministicId();
        designer.SetIcon("icon-checkbox-dotted-active");

        var general = designer.Group(Groups.General);

        general.Decimal(x => x.Amount).DataType(Shared.Money).Mandatory();
        general.TextBox(x => x.Title).DataType(DataTypeNames.SuggestedAmountTitle);
        general.TextBox(x => x.Description).DataType(Shared.TextBox);

        designer.Save();
    }
}
