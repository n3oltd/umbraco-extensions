using N3O.Umbraco.Cloud.Platforms.Lookups;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class DonationLinkState {
    public decimal? Amount { get; set; }
    public bool? AmountReadonly { get; set; }
    public string AmountSet { get; set; }
    public string Notes { get; set; }
    public bool? NotesReadonly { get; set; }
    public GiftType Frequency { get; set; }
    public ElementLinkFundDimensions FundDimensions { get; set; }
    public DonationButtonAction Action { get; set; }
}
