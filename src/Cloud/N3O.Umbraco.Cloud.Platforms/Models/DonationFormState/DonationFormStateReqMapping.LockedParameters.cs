using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Extensions;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public partial class DonationFormStateReqMapping {
    private List<DonationFormParameter> GetLockedParameters(IHoldDonationFormStateContent src) {
        var lockedParameters = src.FormState.Fund?.LockedParameters.OrEmpty().ToList();

        if (!lockedParameters.HasAny()) {
            return null;
        }

        return lockedParameters.Select(x => x.ToEnum<DonationFormParameter>().GetValueOrThrow()).ToList();
    }
}
