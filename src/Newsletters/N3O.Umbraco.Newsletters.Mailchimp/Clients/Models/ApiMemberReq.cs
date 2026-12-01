using Newtonsoft.Json;
using System.Collections.Generic;

namespace N3O.Umbraco.Newsletters.Mailchimp.Clients;

public class ApiMemberReq {
    [JsonProperty("email_address")]
    public string EmailAddress { get; set; }

    [JsonProperty("status")]
    public string Status { get; set; }

    [JsonProperty("status_if_new")]
    public string StatusIfNew { get; set; }

    [JsonProperty("merge_fields")]
    public Dictionary<string, string> MergeFields { get; set; }
}
