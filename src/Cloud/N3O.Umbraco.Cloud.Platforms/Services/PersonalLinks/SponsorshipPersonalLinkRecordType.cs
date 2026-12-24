using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Platforms.Clients;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public class SponsorshipPersonalLinkRecordType : IPersonalLinkRecordType {
    private readonly ClientFactory<SponsorshipsClient> _clientFactory;

    public SponsorshipPersonalLinkRecordType(ClientFactory<SponsorshipsClient> clientFactory) {
        _clientFactory = clientFactory;
    }

    public async Task<IReadOnlyDictionary<string, object>> FetchModelsAsync(string id, string bearerToken) {
        var client = _clientFactory.Create(CloudApiTypes.Connect, bearerToken);
        var sponsorship = await client.InvokeAsync(x => x.GetSponsorshipByIdAsync(id));

        var models = new Dictionary<string, object>();
        models["beneficiary"] = sponsorship.Beneficiary;
        models["sponsorship"] = sponsorship;

        return models;
    }

    public string Parameter => "sponsorship";
    public string ReferenceType => "SP";
}
