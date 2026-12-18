using N3O.Umbraco.Content;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IDonationButtonAllocationAccessor {
    string GetContentIdCustomField(ContentProperties content);
    IReadOnlyList<IFundDimension> GetFixedFundDimensions(ContentProperties content);
    Task<IFundDimensionValues> GetFundDimensionsAsync(ContentProperties content,
                                                      CancellationToken cancellationToken = default);
}
