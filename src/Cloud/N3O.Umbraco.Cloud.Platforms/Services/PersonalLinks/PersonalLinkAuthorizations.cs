using Microsoft.AspNetCore.Http;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using System;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms;

public class PersonalLinkAuthorizations : IPersonalLinkAuthorizations {
    private const string CookiePrefix = "n3o_personal_link_";
    private const int MaxKept = 10;

    private readonly IHttpContextAccessor _httpContextAccessor;

    public PersonalLinkAuthorizations(IHttpContextAccessor httpContextAccessor) {
        _httpContextAccessor = httpContextAccessor;
    }

    public void Forget(EntityId id) {
        _httpContextAccessor.HttpContext.Response.Cookies.Delete(GetCookieName(id), GetCookieOptions());
    }

    public string Get(EntityId id) {
        return _httpContextAccessor.HttpContext?.Request.Cookies[GetCookieName(id)];
    }

    public void Keep(EntityId id, string accountAuthorization) {
        var httpContext = _httpContextAccessor.HttpContext;
        var cookieName = GetCookieName(id);
        var cookieOptions = GetCookieOptions();

        // Browsers send the cookies they have held longest first
        var others = httpContext.Request
                                .Cookies
                                .Keys
                                .Where(x => x.StartsWith(CookiePrefix, StringComparison.Ordinal) && x != cookieName)
                                .ToList();

        others.SkipLast(MaxKept - 1).Do(x => httpContext.Response.Cookies.Delete(x, cookieOptions));

        httpContext.Response.Cookies.Append(cookieName, accountAuthorization, cookieOptions);
    }

    private string GetCookieName(EntityId id) {
        return $"{CookiePrefix}{id.Value:N}";
    }

    private CookieOptions GetCookieOptions() {
        var cookieOptions = new CookieOptions();
        cookieOptions.HttpOnly = true;
        cookieOptions.IsEssential = true;
        cookieOptions.Path = "/";
        cookieOptions.SameSite = SameSiteMode.Lax;
        cookieOptions.Secure = true;

        return cookieOptions;
    }
}
