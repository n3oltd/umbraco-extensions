using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Media;
using System.Net;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Extensions;

public static class ProjectContentExtensions {
    public static DonationFormContentReq ToDonationFormContentReq(this ProjectContent project,
                                                                  IMediaUrl mediaUrl,
                                                                  IPlatformsMediaUrlBuilder mediaUrlBuilder) {
        var req = new DonationFormContentReq();
        req.Summary = project.Summary;
        req.Description = $"<p>{WebUtility.HtmlEncode(project.Summary)}</p>".ToRichTextContentReq();
        req.Image = project.Image.ToImageSimpleContentReq(mediaUrl, mediaUrlBuilder);

        return req;
    }
}
