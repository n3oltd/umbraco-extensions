using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Cloud.Platforms.Models;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IElementLinkFormatter {
    string Format(ElementLinkCategory category,
                  ElementLinkAction action,
                  IReadOnlyDictionary<string, string> parameters = null,
                  DonationLinkState state = null);
}
