using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using N3O.Umbraco.Blocks.Extensions;
using N3O.Umbraco.Cloud.Extensions;
using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Lookups;
using N3O.Umbraco.Exceptions;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Lookups;
using System.Linq;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.Extensions;

public static class HtmlHelperExtensions {
    public static HtmlString EmbedDockedDonationForm(this IHtmlHelper helper,
                                                     ILookups lookups,
                                                     IPublishedContent content) {
        var page = content.AncestorsOrSelf().FirstOrDefault(x => GetFloatingDonationForm(x).HasValue());

        if (page == null) {
            return HtmlString.Empty;
        }

        var donationFormItem = GetFloatingDonationForm(page).As<IPublishedElement>();
        var element = donationFormItem.GetDonationFormElement(lookups);

        if (element == null) {
            return HtmlString.Empty;
        }

        var label = page.Value<string>(PlatformsConstants.DockedDonationForm.Properties.FloatingTitle);

        var dockedDonationForm = new TagBuilder("n3o-docked-donation-form");

        dockedDonationForm.MergeAttribute("element-kind", element.ElementKind.ToEnumString());

        if (element.ElementKind != ElementKind.DonationForm) {
            var (_, elementId) = ElementId.Parse(element.Id);

            dockedDonationForm.MergeAttribute("element-id", elementId.ToString());
        }

        if (label.HasValue()) {
            dockedDonationForm.MergeAttribute("label", label);
        }

        return new HtmlString(dockedDonationForm.ToHtmlString());
    }

    public static async Task<HtmlString> EmbedElementAsync(this IHtmlHelper helper,
                                                           IPlatformsPageAccessor platformsPageAccessor,
                                                           Element element) {
        var embedCode = element.EmbedCode;
        var platformsPage = await platformsPageAccessor.GetAsync();
        var page = platformsPage?.Page;

        if (page != null) {
            if (element.ElementKind == ElementKind.DonationButton) {
                string idAttribute;
                ElementKind elementKind;
            
                if (page.Kind == PublishedFileKinds.CampaignPage) {
                    idAttribute = page.GetCampaignId();
                    elementKind = ElementKind.DonationButtonCampaign;
                } else if (page.Kind == PublishedFileKinds.OfferingPage) {
                    idAttribute = page.GetOfferingId();
                    elementKind = ElementKind.DonationButtonOffering;
                } else {
                    throw UnrecognisedValueException.For(page.Kind);
                }
            
                embedCode = $"""<n3o-donation-button element-id="{idAttribute}" element-kind="{elementKind.ToEnumString()}"></n3o-donation-button>""";
            } else if (element.ElementKind == ElementKind.DonationForm) {
                ElementKind elementKind;
                string idAttribute;
            
                if (page.Kind == PublishedFileKinds.CampaignPage) {
                    idAttribute = page.GetCampaignId();
                    elementKind = ElementKind.DonationFormCampaign;
                } else if (page.Kind == PublishedFileKinds.OfferingPage) {
                    idAttribute = page.GetOfferingId();
                    elementKind = ElementKind.DonationFormOffering;
                } else {
                    throw UnrecognisedValueException.For(page.Kind);
                }
            
                embedCode = $"""<n3o-donation-form element-id="{idAttribute}" element-kind="{elementKind.ToEnumString()}"></n3o-donation-form>""";
            } else if (element.ElementKind == ElementKind.DonationPopup) {
                string idAttribute;
                ElementKind elementKind;
            
                if (page.Kind == PublishedFileKinds.CampaignPage) {
                    idAttribute = page.GetCampaignId();
                    elementKind = ElementKind.DonationPopupCampaign;
                } else if (page.Kind == PublishedFileKinds.OfferingPage) {
                    idAttribute = page.GetOfferingId();
                    elementKind = ElementKind.DonationPopupOffering;
                } else {
                    throw UnrecognisedValueException.For(page.Kind);
                }
            
                embedCode = $"""<n3o-donation-popup element-id="{idAttribute}" element-kind="{elementKind.ToEnumString()}"></n3o-donation-popup>""";
            }
        }
        
        return embedCode.ToHtmlString();
    }

    private static BlockListModel GetFloatingDonationForm(IPublishedContent content) {
        return content.Value<BlockListModel>(PlatformsConstants.DockedDonationForm.Properties.FloatingDonationForm);
    }
}
