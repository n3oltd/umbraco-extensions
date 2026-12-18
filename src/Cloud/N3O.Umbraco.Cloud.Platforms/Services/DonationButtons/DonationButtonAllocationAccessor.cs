using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public class DonationButtonAllocationAccessor : IDonationButtonAllocationAccessor {
    private readonly IReadOnlyList<IDonationButtonAllocationProvider> _allocationProviders;

    public DonationButtonAllocationAccessor(IEnumerable<IDonationButtonAllocationProvider> allocationProviders) {
        _allocationProviders = allocationProviders.ApplyAttributeOrdering();
    }

    public string GetContentIdCustomField(ContentProperties content) {
        foreach (var allocationProvider in _allocationProviders) {
            var contentIdCustomField = allocationProvider.GetContentIdCustomField(content);

            if (contentIdCustomField.HasValue()) {
                return contentIdCustomField;
            }
        }

        return null;
    }

    public IReadOnlyList<IFundDimension> GetFixedFundDimensions(ContentProperties content) {
        foreach (var allocationProvider in _allocationProviders) {
            var fixedFundDimensions = allocationProvider.GetFixedFundDimensions(content);

            if (fixedFundDimensions.HasValue()) {
                return fixedFundDimensions;
            }
        }

        return null;
    }

    public async Task<IFundDimensionValues> GetFundDimensionsAsync(ContentProperties content,
                                                                   CancellationToken cancellationToken = default) {
        foreach (var allocationProvider in _allocationProviders) {
            var fundDimensions = await allocationProvider.GetFundDimensionsAsync(content, cancellationToken);

            if (fundDimensions.HasValue()) {
                return fundDimensions;
            }
        }

        return null;
    }
}
