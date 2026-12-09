using OutWit.Docs.Framework.Content;

namespace OutWit.Docs.Generator.Services;

/// <summary>
/// Chooses the <c>og:image</c> of a generated page. A page with a cover of its own
/// (frontmatter <c>featuredImage</c>) shares that cover; every other page shares the
/// card <see cref="OgImageGenerator"/> renders for it.
/// </summary>
/// <remarks>
/// A cover is used only when a social network can show it: a raster image (PNG, JPEG,
/// GIF or WebP) given by an absolute http(s) URL, or a site path whose file exists in the
/// output directory. Anything else falls back to the generated card with a warning, so a
/// typo in the frontmatter never ships a broken preview.
/// </remarks>
public sealed class OgImageResolver
{
    #region Constants

    private const string OG_IMAGES_PATH = "og-images";

    #endregion

    #region Static Fields

    private static readonly HashSet<string> SOCIAL_IMAGE_EXTENSIONS =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".gif", ".webp" };

    #endregion

    #region Fields

    private readonly string m_siteUrl;
    private readonly string m_outputPath;

    #endregion

    #region Constructors

    /// <summary>
    /// Create a resolver for one site.
    /// </summary>
    /// <param name="siteUrl">The site's base URL, e.g. <c>https://example.com</c>.</param>
    /// <param name="outputPath">The output directory (wwwroot) a site path is checked against.</param>
    public OgImageResolver(string siteUrl, string outputPath)
    {
        m_siteUrl = siteUrl.TrimEnd('/');
        m_outputPath = outputPath;
    }

    #endregion

    #region Functions

    /// <summary>
    /// The og:image of a content page: its cover when it has a usable one, otherwise
    /// the card generated for it, named <c>{folder}-{slug}.png</c>.
    /// </summary>
    /// <param name="frontmatter">The page's frontmatter, if any.</param>
    /// <param name="folderName">The content folder (plural, e.g. <c>projects</c>), which names the card.</param>
    /// <param name="slug">The page's slug.</param>
    /// <returns>An absolute URL.</returns>
    public string ForContentPage(FrontmatterData? frontmatter, string folderName, string slug)
    {
        return FromFeaturedImage(frontmatter?.FeaturedImage, $"{folderName}/{slug}")
               ?? $"{m_siteUrl}/{OG_IMAGES_PATH}/{folderName}-{slug}.png";
    }

    /// <summary>
    /// The og:image of a page with no content file behind it, from its URL:
    /// the home page gets <c>default.png</c>, <c>/{type}/{slug}/</c> gets <c>{type}-{slug}.png</c>.
    /// </summary>
    /// <param name="canonicalUrl">The page's canonical URL.</param>
    /// <returns>An absolute URL, or an empty string for a page without an image.</returns>
    public string ForUrl(string canonicalUrl)
    {
        var urlPath = canonicalUrl.Replace(m_siteUrl, "").Trim('/');

        if (string.IsNullOrEmpty(urlPath))
            return $"{m_siteUrl}/{OG_IMAGES_PATH}/default.png";

        var segments = urlPath.Split('/');
        if (segments.Length >= 2)
            return $"{m_siteUrl}/{OG_IMAGES_PATH}/{segments[0]}-{segments[1]}.png";

        return "";
    }

    /// <summary>
    /// The absolute URL of a cover a social network can show, or <c>null</c>
    /// when there is no cover or it cannot be used (a warning says why).
    /// </summary>
    /// <param name="featuredImage">The frontmatter value: a site path or an http(s) URL.</param>
    /// <param name="pageName">The page, as named in a warning.</param>
    /// <returns>An absolute URL, or <c>null</c>.</returns>
    public string? FromFeaturedImage(string? featuredImage, string pageName)
    {
        if (string.IsNullOrWhiteSpace(featuredImage))
            return null;

        var value = featuredImage.Trim();

        // On Unix "/img/x.png" parses as an absolute file:// URI, so check the scheme.
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute)
            && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            if (!IsSocialImage(absolute.AbsolutePath))
            {
                Warn(pageName, value, "is not a PNG, JPEG, GIF or WebP image");
                return null;
            }

            return absolute.AbsoluteUri;
        }

        return FromSitePath(value, pageName);
    }

    #endregion

    #region Tools

    private string? FromSitePath(string value, string pageName)
    {
        var queryStart = value.IndexOfAny(['?', '#']);
        var path = queryStart < 0 ? value : value[..queryStart];
        var query = queryStart < 0 || value[queryStart] == '#' ? "" : value[queryStart..].Split('#')[0];

        // Blazor pages resolve a relative src against <base href="/">, so "img/x.png",
        // "./img/x.png" and "/img/x.png" all mean the same file.
        while (path.StartsWith("./", StringComparison.Ordinal))
            path = path[2..];

        var segments = Uri.UnescapeDataString(path.TrimStart('/'))
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0 || segments.Any(s => s is "." or ".."))
        {
            Warn(pageName, value, "is not a path inside the site");
            return null;
        }

        if (!IsSocialImage(segments[^1]))
        {
            Warn(pageName, value, "is not a PNG, JPEG, GIF or WebP image");
            return null;
        }

        var filePath = Path.Combine([m_outputPath, .. segments]);
        if (!File.Exists(filePath))
        {
            Warn(pageName, value, $"was not found at {filePath}");
            return null;
        }

        return $"{m_siteUrl}/{string.Join('/', segments.Select(Uri.EscapeDataString))}{query}";
    }

    private static bool IsSocialImage(string path)
    {
        return SOCIAL_IMAGE_EXTENSIONS.Contains(Path.GetExtension(path));
    }

    private static void Warn(string pageName, string value, string reason)
    {
        Console.WriteLine($"    Warning: {pageName}: featuredImage '{value}' {reason}; og:image uses the generated card.");
    }

    #endregion
}
