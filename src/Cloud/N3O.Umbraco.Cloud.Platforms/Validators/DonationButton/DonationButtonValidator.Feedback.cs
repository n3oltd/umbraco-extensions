using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class FeedbackDonationButtonValidator : DonationButtonValidator<FeedbackScheme> {
    public FeedbackDonationButtonValidator(IContentHelper contentHelper,
                                           IDonationButtonAllocationAccessor allocationAccessor,
                                           IFundStructureAccessor fundStructureAccessor,
                                           ILookups lookups)
        : base(contentHelper, allocationAccessor, fundStructureAccessor, lookups) { }

    protected override void ValidateContentIdCustomField(ContentProperties content,
                                                         IContentProperty itemProperty,
                                                         FeedbackScheme item,
                                                         string alias) {
        var definition = item.GetFeedbackCustomFieldDefinition(alias);

        if (definition == null) {
            ErrorResult(itemProperty, $"must be a scheme with the custom field {alias.Quote()}");

            return;
        }

        var contentId = new FeedbackNewCustomFieldReq();
        contentId.Alias = alias;
        contentId.Text = content.Id.ToString();

        if (definition.Type != FeedbackCustomFieldTypes.Text || !contentId.PassesValidation(definition)) {
            ErrorResult(itemProperty,
                        $"must be a scheme whose custom field {alias.Quote()} holds the content's key as text");
        }
    }

    protected override void ValidateItem(ContentProperties content,
                                         IContentProperty itemProperty,
                                         FeedbackScheme item,
                                         IContentProperty priceProperty,
                                         decimal amount) {
        ValidatePrice(priceProperty, amount, item);
    }

    protected override string FormStateAlias => PlatformsConstants.DonationFormState.Feedback;
    protected override string ItemAlias => AliasHelper<FeedbackDonationFormStateContent>.PropertyAlias(x => x.Scheme);
}
