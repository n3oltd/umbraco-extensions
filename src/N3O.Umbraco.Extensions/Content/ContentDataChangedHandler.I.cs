using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Content;

public interface IContentDataChangedHandler {
    Task HandleAsync(IPublishedContent content, CancellationToken cancellationToken = default);
}
