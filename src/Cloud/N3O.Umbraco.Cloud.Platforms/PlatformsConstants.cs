using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms;

public static class PlatformsConstants {
    public const string BackOfficeApiName = "PlatformsBackOffice";
    public const string DevToolsApiName = "PlatformsDevTools";

    public static class Campaigns {
        public const string CompositionAlias = "platformsCampaign";
        public const string Qurbani = "platformsQurbaniCampaign";
        public const string Giving = "platformsGivingCampaign";
        public const string Standard = "platformsStandardCampaign";
        public const string Telethon = "platformsTelethonCampaign";
        
        public const string ScheduledGiving = "platformsScheduledGivingCampaign";
        public const string RegularGiving = "platformsRegularGivingCampaign";

        public static class Properties {
            public const string HeroImage = "heroImage";
            public const string PageContent = "campaignPageContent";
            public const string PageContentAdditional = "campaignPageContentAdditional";
        }
    }

    public static class Configuration {
        public static readonly string Section = "Platforms";
    }

    public static class CrossSells {
        public const string CompositionAlias = "platformsCrossSell";
        public const string ContainerAlias = "platformsCrossSells";
        public const string Feedback = "platformsFeedbackCrossSell";
        public const string Fund = "platformsFundCrossSell";
        public const string Qurbani = "platformsQurbaniCrossSell";
        public const string Sponsorship = "platformsSponsorshipCrossSell";
    }

    public static class CrowdfundingCampaigns {
        public const string Alias = "platformsCrowdfundingCampaigns";

        public static class CrowdfundingCampaign {
            public const string Alias = "platformsCrowdfundingCampaign";
            public const string AllowedOfferingRequiredError = "At least one allowed offering must be selected";
            public const string CampaignTakenError = "This campaign already has a crowdfunding campaign";
            public const string NewContentName = "New Crowdfunding Campaign";
            public const string OfferingAllowedTwiceError = "An offering can only be allowed once";
            public const string OfferingNotInCampaignError = "Allowed offerings must belong to the selected campaign";
            public const string SuggestedAmountNotPositiveError = "Suggested amounts must be greater than zero";

            public static class AllowedOffering {
                public const string Alias = "platformsCrowdfundingCampaignAllowedOffering";
            }

            public static class Properties {
                public const string Campaign = "campaign";
                public const string PageContent = "page";
                public const string PageContentAdditional = "pageAdditionalContent";
                public const string PageHeroImage = "pageHeroImage";
                public const string PageTemplateContent = "pageTemplate";
                public const string PageTemplateContentAdditional = "pageTemplateAdditionalContent";
                public const string PageTemplateHeroImage = "pageTemplateHeroImage";
            }
        }
    }

    public static class DonationFormContent {
        public const string CompositionAlias = "platformsDonationFormContent";
    }

    public static class DonationFormItems {
        public const string CompositionAlias = "platformsDonationFormItem";
        public const string Campaign = "platformsCampaignDonationFormItem";
        public const string Offering = "platformsOfferingDonationFormItem";

        public static class Properties {
            public const string Campaign = "campaign";
            public const string Offering = "offering";
        }
    }

    public static class DonationFormState {
        public const string CompositionAlias = "platformsDonationFormState";
        public const string Feedback = "platformsFeedbackDonationFormState";
        public const string Fund = "platformsFundDonationFormState";
        // Sites seeded under this alias still list it in their suggested amounts data type.
        public const string LegacySuggestedAmount = "platformsSuggestedAmount";
        public const string Qurbani = "platformsQurbaniDonationFormState";
        public const string Sponsorship = "platformsSponsorshipDonationFormState";
        public const string SuggestedAmount = "platformsDonationFormStateSuggestedAmount";
    }

    public static class ElementLinkFragmentKeys {
        public const string ElementLink = "n3o";
    }

    public static class Feeds {
        public const string Alias = "feeds";

        public static class Feed {
            public const string Alias = "feed";
        }

        public static class Item {
            public const string Alias = "feedsItem";
        }

        public static class Folders {
            public const string ApprovedFolder = "feedsApprovedFolder";
            public const string RejectedFolder = "feedsRejectedFolder";
            public const string ArchivedFolder = "feedsArchivedFolder";
        }
    }

    public static class Offerings {
        public const string CompositionAlias = "platformsOffering";
        public const string Feedback = "platformsFeedbackOffering";
        public const string Fund = "platformsFundOffering";
        public const string Qurbani = "platformsQurbaniOffering";
        public const string Sponsorship = "platformsSponsorshipOffering";

        public static class Properties {
            public const string LegacyAllowCrowdfunding = "allowCrowdfunding";
        }
    }

    public static class Platforms {
        public const string Alias = "platforms";
    }

    public static class PlatformsJs {
        public const string Filename = "platforms.js";
        public const string Folder = "v1";
        public const string Path = $"{Folder}/{Filename}";
    }

    public static class Qurbani {
        public static class Season {
            public const string Alias = "platformsQurbaniSeason";

            public static class Category {
                public const string Alias = "platformsQurbaniSeasonCategory";
            }
        }
    }

    public static class Webhooks {
        public static class EventTypes {
            public static class Campaign {
                public const string Created = "campaign.created";
                public const string Deleted = "campaign.deleted";
                public const string Updated = "campaign.updated";
            }

            public static class Crowdfunder {
                public const string Created = "crowdfunder.created";
                public const string Deleted = "crowdfunder.deleted";
                public const string Updated = "crowdfunder.updated";
            }

            public static class CrowdfundingCampaign {
                public const string Created = "crowdfundingCampaign.created";
                public const string Deleted = "crowdfundingCampaign.deleted";
                public const string Updated = "crowdfundingCampaign.updated";
            }

            public static class Offering {
                public const string Created = "offering.created";
                public const string Deleted = "offering.deleted";
                public const string Updated = "offering.updated";
            }

            public static readonly IReadOnlyList<string> DeletedPlatformsPages = [
                Campaign.Deleted,
                Crowdfunder.Deleted,
                CrowdfundingCampaign.Deleted,
                Offering.Deleted
            ];

            public static readonly IReadOnlyList<string> PlatformsPages = [
                Campaign.Created,
                Campaign.Deleted,
                Campaign.Updated,
                Crowdfunder.Created,
                Crowdfunder.Deleted,
                Crowdfunder.Updated,
                CrowdfundingCampaign.Created,
                CrowdfundingCampaign.Deleted,
                CrowdfundingCampaign.Updated,
                Offering.Created,
                Offering.Deleted,
                Offering.Updated
            ];
        }

        public static class HookIds {
            public const string Campaigns = "campaigns";
            public const string ContentCollection = "contentCollection";
            public const string ContentLibrary = "contentLibrary";
            public const string CrossSells = "crossSells";
            public const string Crowdfunder = nameof(Crowdfunder);
            public const string CrowdfundingCampaigns = "crowdfundingCampaigns";
            public const string ManagedContent = "managedContent";
            public const string Offerings = "offerings";
            public const string PlatformsPages = "platformsPages";
            public const string QurbaniSeason = "qurbaniSeason";
            public const string ZakatSettings = "zakatSettings";
        }
    }

    public static class Zakat {
        public static class Settings {
            public static class Calculator {
                public const string Alias = "zakatCalculatorSettings";

                public static class Field {
                    public const string Alias = "zakatCalculatorFieldSettings";
                }

                public static class Section {
                    public const string Alias = "zakatCalculatorSectionSettings";
                }
            }
        }
    }
}
