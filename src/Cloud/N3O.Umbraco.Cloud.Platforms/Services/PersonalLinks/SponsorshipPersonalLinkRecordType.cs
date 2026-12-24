using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Entities;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public class SponsorshipPersonalLinkRecordType : IPersonalLinkRecordType {
    private readonly Lazy<ClientFactory<SponsorshipsClient>> _clientFactory;

    public SponsorshipPersonalLinkRecordType(Lazy<ClientFactory<SponsorshipsClient>> clientFactory) {
        _clientFactory = clientFactory;
    }

    public async Task<IReadOnlyDictionary<string, object>> FetchModelsAsync(EntityId id,
                                                                            string bearerToken,
                                                                            CancellationToken cancellationToken = default) {
        var client = _clientFactory.Value.Create(CloudApiTypes.Connect, bearerToken);

        var sponsorship = await client.InvokeAsync(x => x.GetSponsorshipByIdAsync(id, cancellationToken));

        var models = new Dictionary<string, object>();
        models[PlatformsConstants.PersonalLinks.Models.Beneficiary] = sponsorship.Beneficiary;
        models[PlatformsConstants.PersonalLinks.Models.Sponsorship] = sponsorship;

        return models;
    }

    public string Parameter => "sponsorship";
    public string ReferenceType => "SP";
}
