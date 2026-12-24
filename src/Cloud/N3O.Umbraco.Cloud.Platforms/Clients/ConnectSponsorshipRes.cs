using Newtonsoft.Json;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Clients;

public partial class ConnectSponsorshipRes {
    [JsonExtensionData]
    public IDictionary<string, object> AdditionalData { get; set; }
}
