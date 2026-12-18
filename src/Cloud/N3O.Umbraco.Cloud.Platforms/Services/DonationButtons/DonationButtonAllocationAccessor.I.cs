using N3O.Umbraco.Content;
using N3O.Umbraco.Giving.Allocations.Models;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IDonationButtonAllocationAccessor {
    string GetContentIdCustomField(ContentProperties content);
    Task<IFundDimensionValues> GetFundDimensionsAsync(ContentProperties content,
                                                      CancellationToken cancellationToken = default);
}
