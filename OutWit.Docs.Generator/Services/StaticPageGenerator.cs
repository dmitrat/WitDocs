using System.Text;
using System.Text.RegularExpressions;
using OutWit.Docs.Generator.Commands;
using OutWit.Docs.Framework.Content;
using OutWit.Docs.Framework.Configuration;
using OutWit.Docs.Framework.Services;

namespace OutWit.Docs.Generator.Services;

/// <summary>
/// Generates static HTML pages from markdown content for SEO/SSG.
/// Pre-rendered HTML is visible to crawlers, Blazor hydrates after loading.
/// </summary>
public partial class StaticPageGenerator
{
    #region Constants

    private const int HOME_RECENT_POSTS = 5;
    private const int CARD_SUMMARY_LENGTH = 200;

    #endregion

    #region Fields

    private readonly GeneratorConfig m_config;
    private readonly SiteConfig? m_siteConfig;
    private readonly string m_siteUrl;
    private readonly string m_siteName;
    private readonly MarkdownService m_markdown;
    private readonly OgImageResolver m_ogImages;
    private readonly ContentParser m_contentParser = new();
    private string m_templateHtml = "";

    #endregion

    #region Constructors

    public StaticPageGenerator(GeneratorConfig config, SiteConfig? siteConfig, string siteUrl, string siteName)
    {
        m_config = config;
        m_siteConfig = siteConfig;
        m_siteUrl = siteUrl.TrimEnd('/');
        m_siteName = siteName;

        // Reuse the framework's markdown pipeline so SSG HTML matches the live app
        // (auto heading ids for anchors, task lists, emoji, frontmatter handling),
        // honoring the site's raw-HTML policy.
        m_markdown = new MarkdownService(siteConfig?.AllowRawHtml ?? true);
        m_ogImages = new OgImageResolver(m_siteUrl, config.OutputPath, siteConfig?.Seo.DefaultImage);
    }

    #endregion

    #region Functions

    /// <summary>
    /// Generate static HTML pages for all content.
    /// </summary>
    public async Task GenerateAsync(ContentIndex contentIndex, CancellationToken cancellationToken = default)
    {
        // Load template HTML
        var templatePath = Path.Combine(m_config.OutputPath, "index.html");
        if (!File.Exists(templatePath))
        {
            Console.WriteLine("  Warning: index.html template not found, skipping static page generation");
            return;
        }

        m_templateHtml = WithoutEarlierHeadBlocks(await File.ReadAllTextAsync(templatePath, cancellationToken));

        var stats = new GenerationStats();

        // Detail pages
        await ProcessContentFolderAsync("blog", "blog", contentIndex.Blog, stats, cancellationToken);
        await ProcessContentFolderAsync("projects", "project", contentIndex.Projects, stats, cancellationToken);
        await ProcessContentFolderAsync("articles", "article", contentIndex.Articles, stats, cancellationToken);
        await ProcessContentFolderAsync("docs", "docs", contentIndex.Docs, stats, cancellationToken);

        // Dynamic sections
        foreach (var (sectionName, files) in contentIndex.Sections)
        {
            var section = m_siteConfig?.ContentSections?.FirstOrDefault(s => s.Folder == sectionName);
            var route = string.IsNullOrEmpty(section?.Route) ? sectionName : section!.Route;

            if (section?.LandingPage == true && files.Count > 0)
            {
                // Lead page lives at the short section route itself (/{route}/);
                // the remaining pages keep /{route}/{slug}/.
                await RenderSectionFileAsync(sectionName, files[0], route, stats, cancellationToken);
                foreach (var file in files.Skip(1))
                {
                    var slug = ContentHelpers.GetSlugFromPath(file);
                    await RenderSectionFileAsync(sectionName, file, $"{route}/{slug}", stats, cancellationToken);
                }
            }
            else
            {
                foreach (var file in files)
                {
                    var slug = ContentHelpers.GetSlugFromPath(file);
                    await RenderSectionFileAsync(sectionName, file, $"{route}/{slug}", stats, cancellationToken);
                }
            }

            stats.Sections++;
        }

        // Home page (the root index.html) — most important page for crawlers
        await GenerateHomePageAsync(contentIndex, stats, cancellationToken);

        // List pages for main routes
        await GenerateListPagesAsync(contentIndex, stats, cancellationToken);

        Console.WriteLine($"  Generated {stats.Total} static HTML pages:");
        Console.WriteLine($"    Blog: {stats.Blog}, Projects: {stats.Projects}, Articles: {stats.Articles}, Docs: {stats.Docs}, Sections: {stats.SectionItems}, Pages: {stats.Pages}");
    }

    #endregion

    #region Detail Pages

    private async Task ProcessContentFolderAsync(
        string folderName,
        string routePrefix,
        List<string> files,
        GenerationStats stats,
        CancellationToken cancellationToken)
    {
        var folderPath = Path.Combine(m_config.ContentPath, folderName);
        if (!Directory.Exists(folderPath))
            return;

        foreach (var file in files)
        {
            var filePath = Path.Combine(folderPath, file);
            if (!File.Exists(filePath))
                continue;

            try
            {
                var slug = ContentHelpers.GetSlugFromPath(file);
                var markdown = await File.ReadAllTextAsync(filePath, cancellationToken);
                var (frontmatter, content) = ContentHelpers.ExtractFrontmatter(markdown);

                // Embedded [[Component]]s can't render to static HTML — degrade them
                // (block: keep inner content, self-closing: drop) so crawlers never
                // see raw [[...]] markup.
                content = m_contentParser.StripComponentsForStaticHtml(content);
                var htmlContent = m_markdown.ToHtml(content);
                var pageHtml = GenerateStaticPage(
                    title: frontmatter?.Title ?? slug,
                    description: frontmatter?.Description ?? frontmatter?.Summary ?? "",
                    htmlContent: htmlContent,
                    // A page may declare its canonical elsewhere (a copy republished
                    // from another site); fall back to its own URL.
                    canonicalUrl: string.IsNullOrWhiteSpace(frontmatter?.CanonicalUrl)
                        ? $"{m_siteUrl}/{routePrefix}/{slug}/"
                        : frontmatter!.CanonicalUrl!.Trim(),
                    ogType: "article",
                    publishDate: frontmatter?.PublishDate,
                    tags: frontmatter?.Tags,
                    // The page's own cover, else the card OgImageGenerator names
                    // {folder}-{slug}. Resolved from the folder: the canonical URL uses the
                    // singular route prefix (projects -> /project), so auto-detection would
                    // look for project-{slug}.png and miss the folder-named projects-{slug}.png.
                    ogImageUrlOverride: m_ogImages.ForContentPage(frontmatter, folderName, slug));

                var outputDir = Path.Combine(m_config.OutputPath, routePrefix, slug);
                Directory.CreateDirectory(outputDir);
                await File.WriteAllTextAsync(Path.Combine(outputDir, "index.html"), pageHtml, cancellationToken);

                IncrementStats(stats, folderName);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"    Warning: Failed to process {file}: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Render a single dynamic-section markdown file to <c>/{urlPath}/index.html</c>.
    /// Used so a landing section can place its lead page at the short route (<c>/{route}/</c>)
    /// while other pages keep <c>/{route}/{slug}/</c>.
    /// </summary>
    private async Task RenderSectionFileAsync(
        string folderName,
        string file,
        string urlPath,
        GenerationStats stats,
        CancellationToken cancellationToken)
    {
        var filePath = Path.Combine(m_config.ContentPath, folderName, file);
        if (!File.Exists(filePath))
            return;

        try
        {
            var slug = ContentHelpers.GetSlugFromPath(file);
            var markdown = await File.ReadAllTextAsync(filePath, cancellationToken);
            var (frontmatter, content) = ContentHelpers.ExtractFrontmatter(markdown);

            content = m_contentParser.StripComponentsForStaticHtml(content);
            var htmlContent = m_markdown.ToHtml(content);
            var pageHtml = GenerateStaticPage(
                title: frontmatter?.Title ?? slug,
                description: frontmatter?.Description ?? frontmatter?.Summary ?? "",
                htmlContent: htmlContent,
                canonicalUrl: string.IsNullOrWhiteSpace(frontmatter?.CanonicalUrl)
                    ? $"{m_siteUrl}/{urlPath}/"
                    : frontmatter!.CanonicalUrl!.Trim(),
                ogType: "article",
                publishDate: frontmatter?.PublishDate,
                tags: frontmatter?.Tags,
                // The page's own cover, else the card OgImageGenerator names {folder}-{slug};
                // resolved explicitly so a landing page (/{route}/) gets its own, not the default.
                ogImageUrlOverride: m_ogImages.ForContentPage(frontmatter, folderName, slug));

            var outputDir = Path.Combine(m_config.OutputPath, Path.Combine(urlPath.Split('/')));
            Directory.CreateDirectory(outputDir);
            await File.WriteAllTextAsync(Path.Combine(outputDir, "index.html"), pageHtml, cancellationToken);

            stats.SectionItems++;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"    Warning: Failed to process {file}: {ex.Message}");
        }
    }

    #endregion

    #region Home Page

    private async Task GenerateHomePageAsync(ContentIndex contentIndex, GenerationStats stats, CancellationToken cancellationToken)
    {
        var description = m_siteConfig?.Seo.Description ?? "";

        var body = new StringBuilder();
        body.Append("<div class=\"static-content container\">");
        body.Append($"<header class=\"page-header\"><h1 class=\"page-header__title\">{ContentHelpers.EscapeHtml(m_siteName)}</h1>");
        if (!string.IsNullOrWhiteSpace(description))
            body.Append($"<p class=\"page-header__lead\">{ContentHelpers.EscapeHtml(description)}</p>");
        body.Append("</header>");

        // Projects section (matches the live home page, which lists projects)
        var projects = await BuildCardListAsync("projects", "project", contentIndex.Projects, cancellationToken);
        if (projects.Count > 0)
            body.Append(RenderCardSection("projects", "Projects", projects));

        // Recent blog posts give crawlers fresh internal links
        var blog = await BuildCardListAsync("blog", "blog", contentIndex.Blog, cancellationToken);
        if (blog.Count > 0)
            body.Append(RenderCardSection("blog", "Latest posts", blog.Take(HOME_RECENT_POSTS).ToList()));

        body.Append("</div>");

        var pageHtml = GenerateStaticPage(
            title: "",                       // empty -> page title is the bare site name, no header duplication
            description: description,
            htmlContent: "",
            canonicalUrl: $"{m_siteUrl}/",
            ogType: "website",
            bodyOverride: body.ToString());

        await File.WriteAllTextAsync(Path.Combine(m_config.OutputPath, "index.html"), pageHtml, cancellationToken);
        stats.Pages++;
    }

    #endregion

    #region List Pages

    private async Task GenerateListPagesAsync(ContentIndex contentIndex, GenerationStats stats, CancellationToken cancellationToken)
    {
        await GenerateContentListPageAsync("Blog", "Articles, notes and updates.", "blog", "blog", "blog", contentIndex.Blog, stats, cancellationToken);
        await GenerateContentListPageAsync("Articles", "Long-form articles.", "articles", "articles", "article", contentIndex.Articles, stats, cancellationToken);
        await GenerateContentListPageAsync("Documentation", "Documentation and guides.", "docs", "docs", "docs", contentIndex.Docs, stats, cancellationToken);

        foreach (var (sectionName, files) in contentIndex.Sections)
        {
            // Landing sections render their lead page at the root, so there is no
            // separate listing page for them.
            var section = m_siteConfig?.ContentSections?.FirstOrDefault(s => s.Folder == sectionName);
            if (section?.LandingPage == true)
                continue;

            var title = char.ToUpperInvariant(sectionName[0]) + sectionName[1..];
            await GenerateContentListPageAsync(title, $"{title} content.", sectionName, sectionName, sectionName, files, stats, cancellationToken);
        }

        // Minimal informational pages (forms — no markdown content to pre-render)
        await GenerateSimplePageAsync("Contact", "Get in touch.", "contact", stats, cancellationToken);
        await GenerateSimplePageAsync("Search", "Search across all content.", "search", stats, cancellationToken);
    }

    private async Task GenerateContentListPageAsync(
        string title,
        string description,
        string route,
        string folderName,
        string detailRoutePrefix,
        List<string> files,
        GenerationStats stats,
        CancellationToken cancellationToken)
    {
        if (files.Count == 0)
            return;

        var cards = await BuildCardListAsync(folderName, detailRoutePrefix, files, cancellationToken);
        if (cards.Count == 0)
            return;

        var body = new StringBuilder();
        body.Append("<div class=\"static-content container\">");
        body.Append($"<header class=\"page-header\"><h1 class=\"page-header__title\">{ContentHelpers.EscapeHtml(title)}</h1></header>");
        body.Append(RenderCardSection(route, title, cards));
        body.Append("</div>");

        var pageHtml = GenerateStaticPage(
            title: title,
            description: description,
            htmlContent: "",
            canonicalUrl: $"{m_siteUrl}/{route}/",
            ogType: "website",
            bodyOverride: body.ToString());

        await WritePageAsync(route, pageHtml, cancellationToken);
        stats.Pages++;
    }

    private async Task GenerateSimplePageAsync(
        string title,
        string description,
        string route,
        GenerationStats stats,
        CancellationToken cancellationToken)
    {
        var pageHtml = GenerateStaticPage(
            title: title,
            description: description,
            htmlContent: $"<p>{ContentHelpers.EscapeHtml(description)}</p>",
            canonicalUrl: $"{m_siteUrl}/{route}/",
            ogType: "website");

        await WritePageAsync(route, pageHtml, cancellationToken);
        stats.Pages++;
    }

    private async Task WritePageAsync(string route, string pageHtml, CancellationToken cancellationToken)
    {
        var outputDir = Path.Combine(m_config.OutputPath, route);
        Directory.CreateDirectory(outputDir);
        await File.WriteAllTextAsync(Path.Combine(outputDir, "index.html"), pageHtml, cancellationToken);
    }

    #endregion

    #region Card Helpers

    private async Task<List<CardInfo>> BuildCardListAsync(
        string folderName,
        string detailRoutePrefix,
        List<string> files,
        CancellationToken cancellationToken)
    {
        var result = new List<CardInfo>();
        var folderPath = Path.Combine(m_config.ContentPath, folderName);
        if (!Directory.Exists(folderPath))
            return result;

        foreach (var file in files)
        {
            var filePath = Path.Combine(folderPath, file);
            var slug = ContentHelpers.GetSlugFromPath(file);
            string title = slug;
            string summary = "";

            if (File.Exists(filePath))
            {
                try
                {
                    var markdown = await File.ReadAllTextAsync(filePath, cancellationToken);
                    var (frontmatter, _) = ContentHelpers.ExtractFrontmatter(markdown);
                    title = frontmatter?.Title ?? slug;
                    var rawSummary = frontmatter?.Summary ?? frontmatter?.Description ?? "";
                    // Lists show a short, clean teaser — strip markdown and cap the length
                    // (some content has multi-paragraph / markdown-formatted summaries).
                    summary = ContentHelpers.TruncateText(ContentHelpers.ExtractPlainText(rawSummary), CARD_SUMMARY_LENGTH);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"    Warning: Failed to read {file} for list: {ex.Message}");
                }
            }

            // Trailing slash → the final 200 URL (Cloudflare 308-redirects the
            // non-slash form), keeping crawler-followed links consistent with canonical/sitemap.
            result.Add(new CardInfo($"/{detailRoutePrefix}/{slug}/", title, summary));
        }

        return result;
    }

    /// <summary>
    /// Render a list of cards using the SAME markup/classes as the live
    /// <c>ContentCard</c> component (.projects-list / .content-card*), so the
    /// pre-rendered content is styled by the framework CSS and matches the
    /// hydrated UI — avoiding a flash of unstyled content before Blazor renders.
    /// </summary>
    private static string RenderCardSection(string id, string heading, List<CardInfo> cards)
    {
        var sb = new StringBuilder();
        sb.Append($"<section id=\"{ContentHelpers.EscapeHtml(id)}\" class=\"projects-section container\">");
        if (!string.IsNullOrEmpty(heading))
            sb.Append($"<h2 class=\"section-title\">{ContentHelpers.EscapeHtml(heading)}</h2>");
        sb.Append("<div class=\"projects-list\">");
        foreach (var card in cards)
        {
            sb.Append("<article class=\"content-card\">");
            sb.Append($"<h2 class=\"content-card__title\"><a href=\"{ContentHelpers.EscapeHtml(card.Url)}\">{ContentHelpers.EscapeHtml(card.Title)}</a></h2>");
            if (!string.IsNullOrWhiteSpace(card.Summary))
                sb.Append($"<div class=\"content-card__description\">{ContentHelpers.EscapeHtml(card.Summary)}</div>");
            sb.Append($"<div class=\"content-card__footer\"><a href=\"{ContentHelpers.EscapeHtml(card.Url)}\" class=\"content-card__more\">More...</a></div>");
            sb.Append("</article>");
        }
        sb.Append("</div></section>");
        return sb.ToString();
    }

    #endregion

    #region Page Generation

    private string GenerateStaticPage(
        string title,
        string description,
        string htmlContent,
        string canonicalUrl,
        string ogType = "website",
        DateTime? publishDate = null,
        List<string>? tags = null,
        string? bodyOverride = null,
        string? ogImageUrlOverride = null)
    {
        var html = m_templateHtml;
        var pageTitle = string.IsNullOrEmpty(title) ? m_siteName : $"{title} - {m_siteName}";
        var metaDescription = EscapeHtmlAttribute(description);

        string fullContent;
        if (bodyOverride != null)
        {
            fullContent = bodyOverride;
        }
        else
        {
            // Build date HTML
            var dateHtml = "";
            if (publishDate.HasValue && publishDate.Value != default)
            {
                var dateFormatted = publishDate.Value.ToString("MMMM d, yyyy");
                var dateIso = publishDate.Value.ToString("yyyy-MM-dd");
                dateHtml = $"<time datetime=\"{dateIso}\">{dateFormatted}</time>";
            }

            // Build tags HTML
            var tagsHtml = "";
            if (tags is { Count: > 0 })
            {
                tagsHtml = "<div class=\"tags\">" +
                    string.Join("", tags.Select(t => $"<span class=\"tag\">{ContentHelpers.EscapeHtml(t)}</span>")) +
                    "</div>";
            }

            // Build header
            var headerHtml = "";
            if (!string.IsNullOrEmpty(title))
            {
                headerHtml = $"""
                    <header class="page-header">
                        <h1 class="page-header__title">{ContentHelpers.EscapeHtml(title)}</h1>
                        {(string.IsNullOrEmpty(dateHtml) ? "" : $"<div class=\"page-header__meta\">{dateHtml}</div>")}
                        {tagsHtml}
                    </header>
                    """;
            }

            fullContent = $"""
                <div class="static-content container">
                    {headerHtml}
                    <article class="prose">
                        {htmlContent}
                    </article>
                </div>
                """;
        }

        // Replace title
        html = TitleRegex().Replace(html, $"<title>{ContentHelpers.EscapeHtml(pageTitle)}</title>");

        // Add/update meta description
        if (MetaDescriptionRegex().IsMatch(html))
        {
            html = MetaDescriptionRegex().Replace(html, $"<meta name=\"description\" content=\"{metaDescription}\" />");
        }
        else
        {
            html = html.Replace("</head>", $"    <meta name=\"description\" content=\"{metaDescription}\" />\n</head>");
        }

        // Build OG image URL (explicit override, else auto-detect from URL pattern).
        // The override is needed for landing pages whose canonical URL (/{route}/)
        // has a single segment and would otherwise fall back to the default image.
        var ogImageUrl = ogImageUrlOverride ?? m_ogImages.ForUrl(canonicalUrl);

        // Get logo URL for og:logo
        var logoUrl = m_siteConfig != null && !string.IsNullOrEmpty(m_siteConfig.LogoDark)
            ? $"{m_siteUrl}{m_siteConfig.LogoDark}"
            : null;

        // Build OG tags
        var ogImageTag = string.IsNullOrEmpty(ogImageUrl) ? "" : $"\n        <meta property=\"og:image\" content=\"{EscapeHtmlAttribute(ogImageUrl)}\" />";
        var ogLogoTag = string.IsNullOrEmpty(logoUrl) ? "" : $"\n        <meta property=\"og:logo\" content=\"{logoUrl}\" />";
        var ogTags = $"""

                <!-- Open Graph (SSG) -->
                <meta property="og:title" content="{EscapeHtmlAttribute(pageTitle)}" />
                <meta property="og:description" content="{metaDescription}" />
                <meta property="og:type" content="{ogType}" />
                <meta property="og:url" content="{canonicalUrl}" />
                <meta property="og:locale" content="en_US" />{ogImageTag}{ogLogoTag}
                <link rel="canonical" href="{canonicalUrl}" />
            """;

        // Insert OG tags before </head> (only if not already present, to avoid duplicates)
        if (!html.Contains("<!-- Open Graph (SSG) -->"))
            html = html.Replace("</head>", $"{ogTags}\n</head>");

        // Inject the opt-in analytics snippet — same funnel as the OG tags, so every
        // generated page (including the root index.html) carries it.
        html = InjectAnalyticsSnippet(html);

        // Pre-rendered content is VISIBLE by default, so the page is readable without
        // JavaScript and by crawlers straight from the HTML source — no "JavaScript
        // required" dead-end. The inline script below hides it and puts the loading
        // indicator in its place only when JS is available; Blazor then renders the live
        // UI (same content), so JS users see a spinner → hydrated app with no flash.
        //
        // The indicator waits in a <script type="text/html"> block, not in a hidden div:
        // a reader that takes the text without applying CSS (AI agents, link previews,
        // reader services) ignores display:none and ended every page with "Loading...".
        // Every text extractor drops script elements, and a browser neither runs nor
        // shows a script of that type.
        var loadingIndicator = OriginalAppInner(m_templateHtml);
        var appContent =
            "\n                <div class=\"ssg-prerender\">\n" +
            fullContent +
            "\n                </div>\n" +
            "                <script type=\"text/html\" class=\"ssg-loading\">\n" +
            EscapeScriptData(loadingIndicator) +
            "\n                </script>\n" +
            "                <script>(function(){var a=document.getElementById('app');if(!a)return;" +
            "var c=a.querySelector('.ssg-prerender');var s=a.querySelector('.ssg-loading');" +
            "if(c)c.style.display='none';if(s)s.insertAdjacentHTML('afterend',s.textContent);})();</script>\n            ";

        html = ReplaceAppContent(html, appContent);

        return html;
    }

    #endregion

    #region Tools

    /// <summary>
    /// Inject the opt-in analytics tracker snippet before &lt;/head&gt;.
    /// Provider-agnostic contract: script URL + <c>data-website-id</c>
    /// (+ optional <c>data-domains</c>, <c>data-exclude-search</c>).
    /// No-op when the analytics section is absent or incomplete.
    /// </summary>
    private string InjectAnalyticsSnippet(string html)
    {
        var analytics = m_siteConfig?.Analytics;
        if (analytics == null ||
            string.IsNullOrWhiteSpace(analytics.ScriptUrl) ||
            string.IsNullOrWhiteSpace(analytics.WebsiteId))
            return html;

        if (html.Contains("<!-- Analytics (SSG) -->"))
            return html;

        var domainsAttr = string.IsNullOrWhiteSpace(analytics.Domains)
            ? ""
            : $" data-domains=\"{EscapeHtmlAttribute(analytics.Domains)}\"";
        var excludeSearchAttr = analytics.ExcludeSearch ? " data-exclude-search=\"true\"" : "";

        var snippet =
            "\n        <!-- Analytics (SSG) -->\n" +
            $"        <script defer src=\"{EscapeHtmlAttribute(analytics.ScriptUrl)}\"" +
            $" data-website-id=\"{EscapeHtmlAttribute(analytics.WebsiteId)}\"{domainsAttr}{excludeSearchAttr}></script>";

        return html.Replace("</head>", $"{snippet}\n</head>");
    }

    /// <summary>
    /// The template without the head blocks an earlier run wrote into it: the Open Graph
    /// block with the canonical link, and the analytics snippet.
    ///
    /// The template is the output directory's own index.html, and the home page is written
    /// back to that file, so a second run reads the first run's home page. Both blocks are
    /// added only where the page has none yet, so every page of the second run kept the
    /// home page's canonical, og:url and og:image. Each pattern takes exactly what its
    /// insertion added, so repeated runs give the same file.
    /// </summary>
    private static string WithoutEarlierHeadBlocks(string html)
    {
        html = OpenGraphBlockRegex().Replace(html, "");
        return AnalyticsBlockRegex().Replace(html, "");
    }

    /// <summary>
    /// The template's own loading indicator: the inner content of
    /// &lt;div id="app"&gt;, with any earlier injection of ours unwrapped.
    ///
    /// The template is read from the output directory's own index.html, and the home
    /// page is written back to that same file, so on a second run the "template" is
    /// the previous run's output. Taking its app inner verbatim would make the whole
    /// previous injection the new loading indicator, and each run would nest another
    /// copy of the home page inside the last. Every injection keeps the indicator in
    /// its <c>.ssg-loading</c> holder, so unwrapping that recovers the original however
    /// many times the generator has already run over the file.
    /// </summary>
    private static string OriginalAppInner(string html)
    {
        var inner = ExtractAppInner(html);

        // One turn per accumulated layer; a file that has never been generated over
        // exits on the first check.
        while (inner.Contains("ssg-prerender", StringComparison.OrdinalIgnoreCase))
        {
            var unwrapped = UnwrapLoadingHolder(inner);
            if (string.IsNullOrEmpty(unwrapped) || unwrapped.Length >= inner.Length)
                break;

            inner = unwrapped;
        }

        // Trimmed, so that unwrapping is exactly the inverse of wrapping: the injection
        // puts a newline either side of the indicator, and without this the second run
        // would keep those and the third would keep the second's, growing the file by a
        // little whitespace each time even with the nesting gone.
        return inner.Trim();
    }

    /// <summary>
    /// The content of an injection's <c>.ssg-loading</c> holder: the
    /// <c>&lt;script type="text/html"&gt;</c> written since 2.4.2, or the hidden
    /// <c>&lt;div&gt;</c> of earlier versions, so a file generated by either unwraps.
    /// Empty when <paramref name="inner"/> has neither.
    /// </summary>
    private static string UnwrapLoadingHolder(string inner)
    {
        var script = LoadingScriptRegex().Match(inner);
        if (script.Success)
            return UnescapeScriptData(script.Groups["body"].Value);

        var div = LoadingDivOpenRegex().Match(inner);
        return div.Success ? ExtractInnerFrom(inner, div) : "";
    }

    /// <summary>
    /// Makes markup safe to hold in a script element: inside one, the first
    /// <c>&lt;/script</c> ends the element whatever its type, so a template whose
    /// loading indicator carries a script of its own would spill the rest of the
    /// indicator onto the page. <see cref="UnescapeScriptData"/> reverses it.
    /// </summary>
    private static string EscapeScriptData(string html)
    {
        return ScriptCloseRegex().Replace(html, @"<\/$1");
    }

    private static string UnescapeScriptData(string text)
    {
        return EscapedScriptCloseRegex().Replace(text, "</$1");
    }

    /// <summary>
    /// Return the original inner content of the &lt;div id="app"&gt; element (the
    /// template's loading indicator), matching the close tag by counting nested div
    /// depth. Used to preserve the spinner while injecting hidden SEO content.
    /// </summary>
    private static string ExtractAppInner(string html)
    {
        var open = AppDivOpenRegex().Match(html);
        return open.Success ? ExtractInnerFrom(html, open) : "";
    }

    /// <summary>
    /// The inner content of the div whose opening tag is <paramref name="open"/>,
    /// matching its close tag by counting nested div depth. A non-greedy regex would
    /// stop at the first nested &lt;/div&gt; and corrupt the markup.
    /// </summary>
    private static string ExtractInnerFrom(string html, Match open)
    {
        var innerStart = open.Index + open.Length;
        var cursor = innerStart;
        var depth = 1;

        while (true)
        {
            var tag = DivTagRegex().Match(html, cursor);
            if (!tag.Success)
                return "";

            if (tag.Value.StartsWith("</", StringComparison.OrdinalIgnoreCase))
            {
                depth--;
                if (depth == 0)
                    return html.Substring(innerStart, tag.Index - innerStart);
            }
            else
            {
                depth++;
            }

            cursor = tag.Index + tag.Length;
        }
    }

    private static string ReplaceAppContent(string html, string innerContent)
    {
        var open = AppDivOpenRegex().Match(html);
        if (!open.Success)
            return html;

        var openStart = open.Index;
        var cursor = open.Index + open.Length;
        var depth = 1;

        while (depth > 0)
        {
            var tag = DivTagRegex().Match(html, cursor);
            if (!tag.Success)
                return html; // malformed template — bail without corrupting

            if (tag.Value.StartsWith("</", StringComparison.OrdinalIgnoreCase))
                depth--;
            else
                depth++;

            cursor = tag.Index + tag.Length;
        }

        var rebuilt = $"<div id=\"app\">{innerContent}</div>";
        return string.Concat(html.AsSpan(0, openStart), rebuilt, html.AsSpan(cursor));
    }

    private static void IncrementStats(GenerationStats stats, string folder)
    {
        switch (folder)
        {
            case "blog": stats.Blog++; break;
            case "projects": stats.Projects++; break;
            case "articles": stats.Articles++; break;
            case "docs": stats.Docs++; break;
            default: stats.SectionItems++; break; // Dynamic sections
        }
    }

    private static string EscapeHtmlAttribute(string text)
    {
        return ContentHelpers.EscapeHtml(text).Replace("\"", "&quot;");
    }

    #endregion

    #region Regex

    [GeneratedRegex(@"<title>[^<]*</title>")]
    private static partial Regex TitleRegex();

    [GeneratedRegex(@"<meta\s+name=""description""\s+content=""[^""]*""[^>]*>")]
    private static partial Regex MetaDescriptionRegex();

    [GeneratedRegex(@"(\r?\n)?[ \t]*<!-- Open Graph \(SSG\) -->.*?<link rel=""canonical""[^>]*>(\r?\n)?", RegexOptions.Singleline)]
    private static partial Regex OpenGraphBlockRegex();

    [GeneratedRegex(@"(\r?\n)?[ \t]*<!-- Analytics \(SSG\) -->\s*<script\b[^>]*></script>(\r?\n)?")]
    private static partial Regex AnalyticsBlockRegex();

    [GeneratedRegex(@"<div\b[^>]*\bid\s*=\s*[""']app[""'][^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex AppDivOpenRegex();

    [GeneratedRegex(@"<div\b[^>]*\bclass\s*=\s*[""']ssg-loading[""'][^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex LoadingDivOpenRegex();

    [GeneratedRegex(@"<script\b[^>]*\bclass\s*=\s*[""']ssg-loading[""'][^>]*>(?<body>.*?)</script\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex LoadingScriptRegex();

    [GeneratedRegex(@"</(script)", RegexOptions.IgnoreCase)]
    private static partial Regex ScriptCloseRegex();

    [GeneratedRegex(@"<\\/(script)", RegexOptions.IgnoreCase)]
    private static partial Regex EscapedScriptCloseRegex();

    [GeneratedRegex(@"</?div\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex DivTagRegex();

    #endregion
}

/// <summary>
/// A single content list entry rendered into list/home pages.
/// </summary>
internal sealed record CardInfo(string Url, string Title, string Summary);

/// <summary>
/// Statistics for generation progress.
/// </summary>
internal sealed class GenerationStats
{
    public int Blog { get; set; }
    public int Projects { get; set; }
    public int Articles { get; set; }
    public int Docs { get; set; }
    public int Sections { get; set; }
    public int SectionItems { get; set; }
    public int Pages { get; set; }

    public int Total => Blog + Projects + Articles + Docs + SectionItems + Pages;
}
