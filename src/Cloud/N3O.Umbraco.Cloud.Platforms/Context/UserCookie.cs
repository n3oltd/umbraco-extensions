using Microsoft.AspNetCore.Http;
using N3O.Umbraco.Context;
using System;

namespace N3O.Umbraco.Cloud.Platforms.Context;

public class UserCookie : ReadOnlyCookie {
    public UserCookie(IHttpContextAccessor httpContextAccessor) : base(httpContextAccessor) { }

    public void SetValue(IResponseCookies responseCookies, string bearerToken, TimeSpan lifetime) {
        var cookieOptions = new CookieOptions();
        // platforms.js expires this cookie on every page load, which a browser refuses for an HttpOnly cookie
        cookieOptions.HttpOnly = true;
        cookieOptions.IsEssential = true;
        cookieOptions.MaxAge = lifetime;
        cookieOptions.Path = "/";
        cookieOptions.SameSite = SameSiteMode.Lax;
        cookieOptions.Secure = true;

        responseCookies.Append(Name, bearerToken, cookieOptions);

        Value = bearerToken;
    }

    protected override string Name => "n3o_user_token";
}
