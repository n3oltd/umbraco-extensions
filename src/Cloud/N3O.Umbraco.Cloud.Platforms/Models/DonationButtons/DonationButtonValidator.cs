using FluentValidation;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Localization;
using N3O.Umbraco.Validation;
using NodaTime;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class DonationButtonValidator : ModelValidator<DonationButton> {
    private const int NameMaxLength = 100;
    private const int ReserveForMaxHours = 2;
    private const int SummaryMaxLength = 200;
    private const int TextMaxLength = 50;

    public DonationButtonValidator(IFormatter formatter) : base(formatter) {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage(Get<Strings>(s => s.SpecifyName));

        RuleFor(x => x.Name)
            .MaximumLength(NameMaxLength)
            .When(x => x.Name.HasValue())
            .WithMessage(Get<Strings>(s => s.NameTooLong_1, NameMaxLength));

        RuleFor(x => x.Text)
            .NotEmpty()
            .WithMessage(Get<Strings>(s => s.SpecifyText));

        RuleFor(x => x.Text)
            .MaximumLength(TextMaxLength)
            .When(x => x.Text.HasValue())
            .WithMessage(Get<Strings>(s => s.TextTooLong_1, TextMaxLength));

        RuleFor(x => x.FormContent.Image)
            .NotNull()
            .When(x => x.FormContent != null)
            .WithMessage(Get<Strings>(s => s.SpecifyImage));

        RuleFor(x => x.FormContent.Summary)
            .NotEmpty()
            .When(x => x.FormContent != null)
            .WithMessage(Get<Strings>(s => s.SpecifySummary));

        RuleFor(x => x.FormContent.Summary)
            .MaximumLength(SummaryMaxLength)
            .When(x => x.FormContent?.Summary.HasValue() == true)
            .WithMessage(Get<Strings>(s => s.SummaryTooLong_1, SummaryMaxLength));

        RuleFor(x => x.ReserveFor)
            .Must(x => x > Duration.Zero && x <= Duration.FromHours(ReserveForMaxHours))
            .When(x => x.ReserveFor != null)
            .WithMessage(Get<Strings>(s => s.ReserveForOutOfRange_1, ReserveForMaxHours));
    }

    public class Strings : ValidationStrings {
        public string NameTooLong_1 => "Name length exceeds the allowed maximum of {0}";
        public string ReserveForOutOfRange_1 => "Reservation must be longer than zero and no longer than {0} hours";
        public string SpecifyImage => "Image must be specified";
        public string SpecifyName => "Name must be specified";
        public string SpecifySummary => "Summary must be specified";
        public string SpecifyText => "Button text must be specified";
        public string SummaryTooLong_1 => "Summary length exceeds the allowed maximum of {0}";
        public string TextTooLong_1 => "Button text length exceeds the allowed maximum of {0}";
    }
}
