using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Exceptions;
using N3O.Umbraco.Cloud.Lookups;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public class CrowdfundingCampaignChecker : ICrowdfundingCampaignChecker {
    private const string CampaignNotFound = "Campaign not found";
    private const string CheckTimedOut = "Timed out checking whether this campaign allows crowdfunding, please try " +
                                         "again. If this keeps happening, contact support";
    private const string CheckUnavailable = "Could not check whether this campaign allows crowdfunding, please try " +
                                            "again. If this keeps happening, contact support";
    private const string NotPermitted = "This campaign cannot be used for crowdfunding";

    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(4);

    private readonly Lazy<ClientFactory<CrowdfundingClient>> _clientFactory;
    private readonly IContentLocator _contentLocator;
    private readonly ILogger<CrowdfundingCampaignChecker> _logger;

    public CrowdfundingCampaignChecker(Lazy<ClientFactory<CrowdfundingClient>> clientFactory,
                                       IContentLocator contentLocator,
                                       ILogger<CrowdfundingCampaignChecker> logger) {
        _clientFactory = clientFactory;
        _contentLocator = contentLocator;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<string>> GetBlockersAsync(Guid campaignKey,
                                                                    CancellationToken cancellationToken) {
        var offeringIds = GetOfferingIds(campaignKey);

        CanEnableCrowdfundingCampaignRes res;

        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken)) {
            timeout.CancelAfter(CheckTimeout);

            try {
                var client = _clientFactory.Value.Create(CloudApiTypes.Engage, bearerToken: null);

                res = await client.InvokeAsync(x => x.CanEnableCrowdfundingCampaignAsync(offeringIds,
                                                                                         campaignKey.ToString(),
                                                                                         timeout.Token));
            } catch (Exception ex) when (IsNotFound(ex)) {
                _logger.LogWarning(ex,
                                   "The crowdfunding service has no campaign {CampaignKey}",
                                   campaignKey);

                return [CampaignNotFound];
            } catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested) {
                _logger.LogError(ex,
                                 "Timed out checking whether campaign {CampaignKey} allows crowdfunding",
                                 campaignKey);

                return [CheckTimedOut];
            } catch (Exception ex) {
                _logger.LogError(ex,
                                 "Error checking whether campaign {CampaignKey} allows crowdfunding: {Error}",
                                 campaignKey,
                                 ex.Message);

                return [CheckUnavailable];
            }
        }

        if (res?.Permitted == null) {
            _logger.LogError("The crowdfunding service did not say whether campaign {CampaignKey} allows crowdfunding",
                             campaignKey);

            return [CheckUnavailable];
        }

        if (res.Permitted.Value) {
            return [];
        }

        var reasons = res.Reasons.OrEmpty().Select(x => x?.Name).Where(x => x.HasValue()).ToList();

        return reasons.HasAny() ? reasons : [NotPermitted];
    }

    private IReadOnlyList<string> GetOfferingIds(Guid campaignKey) {
        var campaign = _contentLocator.ById<CampaignContent>(campaignKey);

        return campaign.OrEmpty(x => x.CrowdfundingOfferings).Select(x => x.Key.ToString()).ToList();
    }

    private static bool IsNotFound(Exception exception) {
        return GetStatusCode(exception) == StatusCodes.Status404NotFound;
    }

    private static int? GetStatusCode(Exception exception) {
        return exception switch {
            ApiException apiException => apiException.StatusCode,
            CloudApiException cloudApiException => GetStatusCode(cloudApiException.Exception),
            _ => null
        };
    }
}
