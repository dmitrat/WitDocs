using System.Text.RegularExpressions;
using Markdig;
using OutWit.Docs.Framework.Content;
using OutWit.Docs.Framework.Utils;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace OutWit.Docs.Generator.Services;

/// <summary>
/// Common helper methods for content processing.
/// Delegates to Framework utilities where possible to avoid duplication.
/// </summary>
public static partial class ContentHelpers
{
    #region Constants

    private const int DEFAULT_MAX_TEXT_LENGTH = 500;

    #endregion

    #region Fields

    private static readonly IDeserializer s_yamlDeserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    // The block and inline syntax the pages use (tables, task lists, footnotes).
    private static readonly MarkdownPipeline PLAIN_TEXT_PIPELINE = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .Use(new HtmlBlockRendererPlainText())
        .Build();

    #endregion

    #region Functions

    /// <summary>
    /// Extract frontmatter from markdown content.
    /// Returns raw markdown content (not HTML) for generator use cases.
    /// </summary>
    /// <param name="markdown">The markdown content with YAML frontmatter.</param>
    /// <returns>Tuple of parsed frontmatter and remaining raw content.</returns>
    public static (FrontmatterData?, string) ExtractFrontmatter(string markdown)
    {
        var match = FrontmatterRegex().Match(markdown);
        if (!match.Success)
            return (null, markdown);

        var yaml = match.Groups[1].Value;
        var content = markdown[match.Length..].Trim();

        try
        {
            var frontmatter = s_yamlDeserializer.Deserialize<FrontmatterData>(yaml);
            return (frontmatter, content);
        }
        catch
        {
            return (null, markdown);
        }
    }

    /// <summary>
    /// Get slug from file path. Extracts filename and delegates to Framework SlugGenerator.
    /// Handles both full paths and relative filenames.
    /// </summary>
    /// <param name="path">Full path or filename.</param>
    /// <returns>Clean slug for URL generation.</returns>
    public static string GetSlugFromPath(string path)
    {
        // Normalize path separators for cross-platform support
        var normalized = path.Replace('\\', '/');
        
        // Handle folder-based content (e.g., "projects/01-biography/index.md")
        if (normalized.EndsWith("/index.md", StringComparison.OrdinalIgnoreCase) ||
            normalized.EndsWith("/index.mdx", StringComparison.OrdinalIgnoreCase))
        {
            // Get parent folder name
            var parts = normalized.Split('/');
            if (parts.Length >= 2)
            {
                var folderName = parts[^2];
                return SlugGenerator.GetSlugFromFilename(folderName);
            }
        }
        
        // Extract just the filename from full path
        var filename = Path.GetFileName(path);
        
        // Use Framework utility
        return SlugGenerator.GetSlugFromFilename(filename);
    }

    /// <summary>
    /// Get order number and slug from file path.
    /// Handles both folder-based and file-based content.
    /// </summary>
    /// <param name="path">Full path or filename like "01-biography/index.md" or "02-guide.md".</param>
    /// <returns>Tuple of (order, slug).</returns>
    public static (int Order, string Slug) GetOrderAndSlugFromPath(string path)
    {
        // Normalize path separators for cross-platform support
        var normalized = path.Replace('\\', '/');
        
        // Handle folder-based content (e.g., "01-biography/index.md")
        if (normalized.EndsWith("/index.md", StringComparison.OrdinalIgnoreCase) ||
            normalized.EndsWith("/index.mdx", StringComparison.OrdinalIgnoreCase))
        {
            // Get parent folder name
            var parts = normalized.Split('/');
            if (parts.Length >= 2)
            {
                var folderName = parts[^2];
                return SlugGenerator.GetOrderAndSlugFromFilename(folderName);
            }
        }
        
        // Extract just the filename from full path
        var filename = Path.GetFileName(path);
        
        // Use Framework utility
        return SlugGenerator.GetOrderAndSlugFromFilename(filename);
    }

    /// <summary>
    /// Extract plain text from markdown content, for search indexing and list teasers.
    /// The markdown is parsed, so only real markup goes away: hyphens, brackets, "C#"
    /// and code stay as written, and a link leaves its text without the address.
    /// </summary>
    /// <param name="markdown">Markdown content, with or without frontmatter.</param>
    /// <returns>The text on one line, with markdown and HTML markup removed.</returns>
    public static string ExtractPlainText(string markdown)
    {
        var content = FrontmatterRegex().Replace(markdown, "");
        // [[Component Alt="..."]] is the site's own syntax, unknown to the parser.
        // Its attributes stay: the Alt of a diagram is worth finding.
        content = ComponentTagRegex().Replace(content, " $1 ");

        var text = Markdown.ToPlainText(content, PLAIN_TEXT_PIPELINE);
        return MultipleSpacesRegex().Replace(text, " ").Trim();
    }

    /// <summary>
    /// Truncate text to specified maximum length.
    /// </summary>
    /// <param name="content">Text to truncate.</param>
    /// <param name="maxLength">Maximum length.</param>
    /// <returns>Truncated text with ellipsis if needed.</returns>
    public static string TruncateText(string content, int maxLength = DEFAULT_MAX_TEXT_LENGTH)
    {
        if (content.Length <= maxLength)
            return content;

        return content[..maxLength] + "...";
    }

    /// <summary>
    /// Escape special characters for XML content.
    /// </summary>
    /// <param name="text">Text to escape.</param>
    /// <returns>XML-safe text.</returns>
    public static string EscapeXml(string text)
    {
        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }

    /// <summary>
    /// Escape special characters for HTML content.
    /// </summary>
    /// <param name="text">Text to escape.</param>
    /// <returns>HTML-safe text.</returns>
    public static string EscapeHtml(string text)
    {
        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;");
    }

    #endregion

    #region Regex

    [GeneratedRegex(@"^---\s*\n([\s\S]*?)\n---\s*\n?", RegexOptions.Compiled)]
    public static partial Regex FrontmatterRegex();

    [GeneratedRegex(@"\[\[(/?[A-Z][^\]]*)\]\]")]
    private static partial Regex ComponentTagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultipleSpacesRegex();

    #endregion
}
