using Newtonsoft.Json;

namespace N3O.Umbraco.Cloud.Platforms.Clients;

// A generated client that has these properties doesn't compile beside this file; delete the file then
public partial class ConnectSponsorshipRes {
    [JsonProperty("beneficiaryFundDimensions")]
    public FundDimensionValues BeneficiaryFundDimensions { get; set; }

    [JsonProperty("beneficiaryGender")]
    public NamedLookupRes BeneficiaryGender { get; set; }

    [JsonProperty("beneficiaryPublicProfileProperties")]
    public object BeneficiaryPublicProfileProperties { get; set; }

    [JsonProperty("beneficiaryReference")]
    public string BeneficiaryReference { get; set; }
}
