using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public interface ICrowdfundingCampaignChecker {
    Task<IReadOnlyCollection<string>> GetBlockersAsync(Guid campaignKey, CancellationToken cancellationToken);
}
