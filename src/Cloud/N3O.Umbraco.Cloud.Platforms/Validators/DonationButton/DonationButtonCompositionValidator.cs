using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.Validators;

public class DonationButtonCompositionValidator : ContentValidator {
    public DonationButtonCompositionValidator(IContentHelper contentHelper) : base(contentHelper) { }

    public override bool IsValidator(ContentProperties content) {
        return content.IsComposedOf(PlatformsConstants.DonationButtons.CompositionAlias);
    }

    public override void Validate(ContentProperties content) {
        if (content.IsComposedOf(PlatformsConstants.DonationFormState.Qurbani)) {
            ErrorResult("A donation button cannot be a Qurbani donation");
        } else if (!content.IsComposedOf(PlatformsConstants.DonationFormState.Feedback) &&
                   !content.IsComposedOf(PlatformsConstants.DonationFormState.Fund) &&
                   !content.IsComposedOf(PlatformsConstants.DonationFormState.Sponsorship)) {
            ErrorResult("A donation button must also compose the feedback, fund or sponsorship donation form state");
        }
    }
}
