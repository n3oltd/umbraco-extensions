using N3O.Umbraco.Cloud.Extensions;
using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Lookups;
using System.Linq;
using System.Threading.Tasks;
using AllocationType = N3O.Umbraco.Cloud.Platforms.Clients.AllocationType;
using Currency = N3O.Umbraco.Financial.Currency;
using PlatformsCurrency = N3O.Umbraco.Cloud.Platforms.Clients.Currency;

namespace N3O.Umbraco.Cloud.Platforms.Extensions;

public static class AllocationIntentReqExtensions {
    public static void SetValueInBaseCurrency(this AllocationIntentWithOptionalValueReq allocationIntent,
                                              ILookups lookups,
                                              decimal? amount) {
        if (amount > 0) {
            allocationIntent.Value = new MoneyReq();
            allocationIntent.Value.Currency = lookups.GetAll<Currency>()
                                                     .Single(x => x.IsBaseCurrency)
                                                     .Code
                                                     .ToEnum<PlatformsCurrency>();
            allocationIntent.Value.Amount = (double) amount;
        }
    }

    public static async Task<AllocationIntentWithOptionalValueReq> ToAllocationIntentWithOptionalValueReqAsync(this DonationFormStateContent formState,
                                                                                                               ICdnClient cdnClient,
                                                                                                               bool includeQurbaniSeason) {
        var fundDimensionValues = formState.GetFixedFundDimensionValues();
        
        var allocationIntent = new AllocationIntentWithOptionalValueReq();
        allocationIntent.Type = formState.Type.ToEnum<AllocationType>();

        allocationIntent.FundDimensions = new OptionalFundDimensionValuesReq();
        allocationIntent.FundDimensions.Dimension1 = fundDimensionValues.Dimension1?.Name;
        allocationIntent.FundDimensions.Dimension2 = fundDimensionValues.Dimension2?.Name;
        allocationIntent.FundDimensions.Dimension3 = fundDimensionValues.Dimension3?.Name;
        allocationIntent.FundDimensions.Dimension4 = fundDimensionValues.Dimension4?.Name;

        if (formState.Type == AllocationTypes.Fund) {
            allocationIntent.Fund = new FundIntentReq();
            allocationIntent.Fund.DonationItem = formState.Fund.DonationItem.Name;
        } else if (formState.Type == AllocationTypes.Feedback) {
            allocationIntent.Feedback = new FeedbackIntentReq();
            allocationIntent.Feedback.New = new NewFeedbackIntentReq();
            allocationIntent.Feedback.New.Scheme = formState.Feedback.Scheme.Id;
        } else if (formState.Type == AllocationTypes.Qurbani) {
            allocationIntent.Qurbani = new QurbaniIntentReq();
            allocationIntent.Qurbani.New = new NewQurbaniIntentReq();
            allocationIntent.Qurbani.New.Item = formState.Qurbani.QurbaniItem.Name;

            if (includeQurbaniSeason) {
                var season = await cdnClient.DownloadSubscriptionContentAsync<PublishedQurbaniSeason>(SubscriptionFiles.QurbaniSeason, JsonSerializers.JsonProvider);

                allocationIntent.Qurbani.New.Season = season.Name;
            }
        } else if (formState.Type == AllocationTypes.Sponsorship) {
            allocationIntent.Sponsorship = new SponsorshipIntentReq();
            allocationIntent.Sponsorship.New = new NewSponsorshipIntentReq();
            allocationIntent.Sponsorship.New.Scheme = formState.Sponsorship.Scheme.Id;
        }

        return allocationIntent;
    }
}
