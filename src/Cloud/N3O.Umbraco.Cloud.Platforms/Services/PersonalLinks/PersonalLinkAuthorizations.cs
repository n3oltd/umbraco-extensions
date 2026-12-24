using Microsoft.AspNetCore.Http;
using N3O.Umbraco.Entities;

namespace N3O.Umbraco.Cloud.Platforms;

public class PersonalLinkAuthorizations : IPersonalLinkAuthorizations {
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PersonalLinkAuthorizations(IHttpContextAccessor httpContextAccessor) {
        _httpContextAccessor = httpContextAccessor;
    }

    public string Get(EntityId recordId) {
        return _httpContextAccessor.HttpContext?.Request.Cookies[GetCookieName(recordId)];
    }

    public void Keep(EntityId recordId, string accountAuthorization) {
        var cookieOptions = new CookieOptions();
        cookieOptions.HttpOnly = true;
        cookieOptions.IsEssential = true;
        cookieOptions.Path = "/";
        cookieOptions.SameSite = SameSiteMode.Lax;
        cookieOptions.Secure = true;

        _httpContextAccessor.HttpContext.Response.Cookies.Append(GetCookieName(recordId),
                                                                 accountAuthorization,
                                                                 cookieOptions);
    }

    private string GetCookieName(EntityId recordId) {
        return $"n3o_personal_link_{recordId.Value:N}";
    }
}
