using HtmlAgilityPack;
using Markdig;
using Microsoft.AspNetCore.Html;

namespace N3O.Umbraco.Markup.Markdown;

public class MarkdownEngine : IMarkupEngine {
    private const int MaxNestedElements = 256;

    private readonly MarkdownPipeline _pipeline;

    public MarkdownEngine(MarkdownPipeline pipeline) {
        _pipeline = pipeline;
    }

    public HtmlString RenderHtml(string content) {
        var html = Markdig.Markdown.ToHtml(content, _pipeline);

        var document = new HtmlDocument();
        document.OptionMaxNestedChildNodes = MaxNestedElements;
        document.LoadHtml(html);

        return new HtmlString(document.DocumentNode.OuterHtml);
    }

    public bool Validate(string content) {
        try {
            RenderHtml(content);

            return true;
        } catch {
            return false;
        }
    }
}
