using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Exceptions;
using N3O.Umbraco.Lookups;
using System.Linq;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.Extensions;

public static class PublishedElementExtensions {
    public static Element GetDonationFormElement(this IPublishedElement donationFormItem, ILookups lookups) {
        switch (donationFormItem.ContentType.Alias) {
            case PlatformsConstants.DonationFormItems.Campaign:
                return donationFormItem.Value<Element>(PlatformsConstants.DonationFormItems.Properties.Campaign);

            case PlatformsConstants.DonationFormItems.Dynamic:
                return lookups.GetAll<Element>().SingleOrDefault(x => x.ElementKind == ElementKind.DonationForm);

            case PlatformsConstants.DonationFormItems.Element:
                return donationFormItem.Value<Element>(PlatformsConstants.DonationFormItems.Properties.Element);

            case PlatformsConstants.DonationFormItems.Offering:
                return donationFormItem.Value<Element>(PlatformsConstants.DonationFormItems.Properties.Offering);

            default:
                throw UnrecognisedValueException.For(donationFormItem.ContentType.Alias);
        }
    }
}
