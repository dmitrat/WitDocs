using OutWit.Docs.Framework.Content;

namespace OutWit.Docs.Generator.Services;

/// <summary>
/// Chooses the <c>og:image</c> of a generated page. A page with a cover of its own
/// (frontmatter <c>featuredImage</c>) shares that cover; every other page shares the
/// card <see cref="OgImageGenerator"/> rendered for it, and without a card the site's
/// <c>seo.defaultImage</c>.
/// </summary>
/// <remarks>
/// Cards are optional, so a card counts only when its file is there: the generator renders
/// the cards before the pages. A page with nothing to share gets no <c>og:image</c>, which
/// is better than one that leads nowhere.
///
/// A cover is used only when a social network can show it: a raster image (PNG, JPEG,
/// GIF or WebP) given by an absolute http(s) URL, or a site path whose file exists in the
/// output directory. Anything else is passed over with a warning, so a
/// typo in the frontmatter never ships a broken preview.
/// </remarks>
public sealed class OgImageResolver
{
    #region Constants

    private const string OG_IMAGES_PATH = "og-images";

    private const string DEFAULT_CARD = "default";

    #endregion

    #region Static Fields

    private static readonly HashSet<string> SOCIAL_IMAGE_EXTENSIONS =
        new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".gif", ".webp" };

    #endregion

    #region Fields

    private readonly string m_siteUrl;
    private readonly string m_outputPath;
    private readonly string m_siteImage;

    #endregion

    #region Constructors

    /// <summary>
    /// Create a resolver for one site.
    /// </summary>
    /// <param name="siteUrl">The site's base URL, e.g. <c>https://example.com</c>.</param>
    /// <param name="outputPath">The output directory (wwwroot) a site path is checked against.</param>
    /// <param name="defaultImage">The site's <c>seo.defaultImage</c>, if any.</param>
    public OgImageResolver(string siteUrl, string outputPath, string? defaultImage = null)
    {
        m_siteUrl = siteUrl.TrimEnd('/');
        m_outputPath = outputPath;
        m_siteImage = FromImage(defaultImage, null) ?? GeneratedCard(DEFAULT_CARD) ?? "";
    }

    #endregion

    #region Functions

    /// <summary>
    /// The og:image of a content page: its cover when it has a usable one, otherwise
    /// the card generated for it, named <c>{folder}-{slug}.png</c>, or the site's image.
    /// </summary>
    /// <param name="frontmatter">The page's frontmatter, if any.</param>
    /// <param name="folderName">The content folder (plural, e.g. <c>projects</c>), which names the card.</param>
    /// <param name="slug">The page's slug.</param>
    /// <returns>An absolute URL, or an empty string when there is nothing to share.</returns>
    public string ForContentPage(FrontmatterData? frontmatter, string folderName, string slug)
    {
        return FromFeaturedImage(frontmatter?.FeaturedImage, $"{folderName}/{slug}")
               ?? GeneratedCard($"{folderName}-{slug}")
               ?? m_siteImage;
    }

    /// <summary>
    /// The og:image of a page with no content file behind it, from its URL:
    /// the home page gets <c>default.png</c>, <c>/{type}/{slug}/</c> gets <c>{type}-{slug}.png</c>,
    /// and every other page, or one without a card, gets the site's image.
    /// </summary>
    /// <param name="canonicalUrl">The page's canonical URL.</param>
    /// <returns>An absolute URL, or an empty string when there is nothing to share.</returns>
    public string ForUrl(string canonicalUrl)
    {
        var urlPath = canonicalUrl.Replace(m_siteUrl, "").Trim('/');

        if (string.IsNullOrEmpty(urlPath))
            return GeneratedCard(DEFAULT_CARD) ?? m_siteImage;

        var segments = urlPath.Split('/');
        if (segments.Length >= 2)
            return GeneratedCard($"{segments[0]}-{segments[1]}") ?? m_siteImage;

        return m_siteImage;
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
        return FromImage(featuredImage, pageName);
    }

    #endregion

    #region Tools

    /// <summary>
    /// The absolute URL of the card with this name, or <c>null</c> when it was not rendered.
    /// </summary>
    private string? GeneratedCard(string name)
    {
        return File.Exists(Path.Combine(m_outputPath, OG_IMAGES_PATH, $"{name}.png"))
            ? $"{m_siteUrl}/{OG_IMAGES_PATH}/{name}.png"
            : null;
    }

    private string? FromImage(string? image, string? pageName)
    {
        if (string.IsNullOrWhiteSpace(image))
            return null;

        var value = image.Trim();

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

    private string? FromSitePath(string value, string? pageName)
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

    /// <summary>
    /// Report a cover that cannot be used. The site's own image has no page name and is not
    /// reported: the default in the settings is a path that many sites never fill.
    /// </summary>
    private static void Warn(string? pageName, string value, string reason)
    {
        if (pageName == null)
            return;

        Console.WriteLine($"    Warning: {pageName}: featuredImage '{value}' {reason}; it is not used as og:image.");
    }

    #endregion
}
