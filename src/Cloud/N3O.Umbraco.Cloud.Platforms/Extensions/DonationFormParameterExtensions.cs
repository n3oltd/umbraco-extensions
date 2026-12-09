using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Extensions;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Extensions;

public static class DonationFormParameterExtensions {
    public static List<Clients.DonationFormParameter> ToLockedParameters(
        this IEnumerable<DonationFormParameter> donationFormParameters) {
        if (!donationFormParameters.HasAny()) {
            return null;
        }

        return donationFormParameters.Select(x => x.ToEnum<Clients.DonationFormParameter>().GetValueOrThrow()).ToList();
    }
}
