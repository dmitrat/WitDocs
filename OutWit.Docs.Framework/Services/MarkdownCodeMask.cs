using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace OutWit.Docs.Framework.Services;

/// <summary>
/// Blanks out the code of a markdown text, so that a search for the site's own syntax
/// (<c>[[Component]]</c>, <c>import</c> lines) does not touch the examples shown in it.
/// </summary>
internal static class MarkdownCodeMask
{
    #region Constants

    private const char FILLER = '\u0001';

    // The same block syntax as the pages; precise locations, because an inline has no
    // usable span without them.
    private static readonly MarkdownPipeline PIPELINE = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .UsePreciseSourceLocation()
        .Build();

    #endregion

    #region Functions

    /// <summary>
    /// Replace the characters of code blocks and inline code with a filler. The result has
    /// the length and the lines of the original, so a position found in it is a position
    /// in the original.
    /// </summary>
    /// <param name="markdown">The markdown text, without frontmatter.</param>
    /// <returns>The text with its code blanked out.</returns>
    public static string Apply(string markdown)
    {
        var chars = markdown.ToCharArray();

        foreach (var node in Markdown.Parse(markdown, PIPELINE).Descendants())
        {
            if (node is not CodeBlock and not CodeInline)
                continue;

            var end = Math.Min(node.Span.End, chars.Length - 1);
            for (var i = Math.Max(node.Span.Start, 0); i <= end; i++)
            {
                if (chars[i] is not '\n' and not '\r')
                    chars[i] = FILLER;
            }
        }

        return new string(chars);
    }

    #endregion
}
