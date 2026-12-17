using Microsoft.AspNetCore.Http;
using N3O.Umbraco.Extensions;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Routing;

namespace N3O.Umbraco.Cloud.Platforms.ContentFinders;

public class ElementLinkContentFinder : IContentFinder {
    private readonly IElementLinkRedirectAccessor _elementLinkRedirectAccessor;

    public ElementLinkContentFinder(IElementLinkRedirectAccessor elementLinkRedirectAccessor) {
        _elementLinkRedirectAccessor = elementLinkRedirectAccessor;
    }

    public async Task<bool> TryFindContent(IPublishedRequestBuilder request) {
        var getPageResult = await _elementLinkRedirectAccessor.GetAsync();

        if (getPageResult.HasValue(x => x.Redirect)) {
            request.SetRedirect(getPageResult.Redirect.GetUrl(QueryString.Empty));
        }

        return false;
    }
}
