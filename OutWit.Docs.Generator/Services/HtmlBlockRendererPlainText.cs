using System.Net;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace OutWit.Docs.Generator.Services;

/// <summary>
/// Writes a raw HTML block as its text. Markdig's plain-text output drops inline tags
/// but copies HTML blocks with their markup, which would put tags into the search index.
/// </summary>
internal sealed partial class HtmlBlockRendererPlainText : HtmlObjectRenderer<HtmlBlock>, IMarkdownExtension
{
    #region Functions

    /// <inheritdoc/>
    protected override void Write(HtmlRenderer renderer, HtmlBlock obj)
    {
        var text = HtmlTagRegex().Replace(obj.Lines.ToString(), " ");
        renderer.Write(WebUtility.HtmlDecode(text));
        renderer.EnsureLine();
    }

    #endregion

    #region IMarkdownExtension

    /// <inheritdoc/>
    public void Setup(MarkdownPipelineBuilder pipeline)
    {
    }

    /// <inheritdoc/>
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
    {
        if (renderer is HtmlRenderer html)
            html.ObjectRenderers.Replace<HtmlBlockRenderer>(this);
    }

    #endregion

    #region Regex

    [GeneratedRegex(@"<!--[\s\S]*?-->|</?[a-zA-Z][^>]*>")]
    private static partial Regex HtmlTagRegex();

    #endregion
}
