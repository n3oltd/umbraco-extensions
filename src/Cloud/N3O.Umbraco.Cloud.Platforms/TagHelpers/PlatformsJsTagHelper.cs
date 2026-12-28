using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Hosting;
using N3O.Umbraco.Cloud.Extensions;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Constants;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.TagHelpers;

[HtmlTargetElement($"{Prefixes.TagHelpers}platforms-js")]
public class PlatformsJsTagHelper : TagHelper {
    private readonly ICloudUrl _cloudUrl;
    private readonly ISubscriptionAccessor _subscriptionAccessor;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public PlatformsJsTagHelper(ICloudUrl cloudUrl,
                                ISubscriptionAccessor subscriptionAccessor,
                                IWebHostEnvironment webHostEnvironment) {
        _cloudUrl = cloudUrl;
        _subscriptionAccessor = subscriptionAccessor;
        _webHostEnvironment = webHostEnvironment;
    }

    public override void Process(TagHelperContext context, TagHelperOutput output) {
        output.TagName = null;

        var scriptTag = new TagBuilder("script");
        scriptTag.Attributes.Add("type", "module");
        scriptTag.Attributes.Add("src", _cloudUrl.ForPlatforms(PlatformsConstants.PlatformsJs.Path));
        scriptTag.Attributes.Add("data-subscription", _subscriptionAccessor.GetSubscription().Id.Code);

        if (_webHostEnvironment.IsStaging()) {
            scriptTag.Attributes.Add("data-stage", PublishingStage.Staging.ToEnumString());
        }

        output.Content.AppendHtmlLine("<!-- N3O Platforms JS (https://n3o.ltd) -->");
        output.Content.AppendHtml(scriptTag.ToHtmlString());
    }
}
