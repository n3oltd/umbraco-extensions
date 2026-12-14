using System;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Options;

public class DonationButtonOptions {
    public Dictionary<string, DonationButtonSources> ContentTypes { get; set; } =
        new Dictionary<string, DonationButtonSources>(StringComparer.InvariantCultureIgnoreCase);

    public DonationButtonSources GetSources(string contentTypeAlias) {
        if (ContentTypes.TryGetValue(contentTypeAlias, out var sources)) {
            return sources;
        } else {
            return null;
        }
    }
}
