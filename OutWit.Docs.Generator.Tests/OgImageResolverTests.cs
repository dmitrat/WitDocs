using NUnit.Framework;
using OutWit.Docs.Framework.Configuration;
using OutWit.Docs.Framework.Content;
using OutWit.Docs.Generator.Commands;
using OutWit.Docs.Generator.Services;

namespace OutWit.Docs.Generator.Tests;

/// <summary>
/// Tests for OgImageResolver: a page's cover becomes its og:image when a social
/// network can show it; otherwise the page keeps the generated card.
/// </summary>
[TestFixture]
public class OgImageResolverTests
{
    #region Constants

    private const string SITE_URL = "https://example.com";

    #endregion

    #region Fields

    private string m_outputDir = null!;

    #endregion

    #region Setup

    [SetUp]
    public void Setup()
    {
        m_outputDir = Path.Combine(Path.GetTempPath(), "OutWit.Test." + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(m_outputDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(m_outputDir))
            Directory.Delete(m_outputDir, true);
    }

    #endregion

    #region Content Page Tests

    [Test]
    public void ForContentPageUsesExistingCoverTest()
    {
        CreateFile("img", "blog", "cover.png");
        var resolver = new OgImageResolver(SITE_URL, m_outputDir);

        var url = resolver.ForContentPage(Cover("/img/blog/cover.png"), "blog", "post");

        Assert.That(url, Is.EqualTo("https://example.com/img/blog/cover.png"));
    }

    [Test]
    public void ForContentPageWithoutCoverUsesGeneratedCardTest()
    {
        CreateFile("og-images", "blog-post.png");
        CreateFile("og-images", "projects-omnibus.png");
        var resolver = new OgImageResolver(SITE_URL, m_outputDir);

        Assert.Multiple(() =>
        {
            Assert.That(resolver.ForContentPage(null, "blog", "post"),
                Is.EqualTo("https://example.com/og-images/blog-post.png"));
            Assert.That(resolver.ForContentPage(new FrontmatterData { Title = "Post" }, "projects", "omnibus"),
                Is.EqualTo("https://example.com/og-images/projects-omnibus.png"));
            Assert.That(resolver.ForContentPage(Cover("   "), "blog", "post"),
                Is.EqualTo("https://example.com/og-images/blog-post.png"));
        });
    }

    [Test]
    public void ForContentPageWithMissingCoverFileUsesGeneratedCardTest()
    {
        CreateFile("og-images", "blog-post.png");
        var resolver = new OgImageResolver(SITE_URL, m_outputDir);

        var url = resolver.ForContentPage(Cover("/img/blog/typo.png"), "blog", "post");

        Assert.That(url, Is.EqualTo("https://example.com/og-images/blog-post.png"));
    }

    [Test]
    public void ForContentPageWithSvgCoverUsesGeneratedCardTest()
    {
        // Social networks do not render SVG previews, even when the file exists.
        CreateFile("img", "blog", "cover.svg");
        CreateFile("og-images", "blog-post.png");
        var resolver = new OgImageResolver(SITE_URL, m_outputDir);

        var url = resolver.ForContentPage(Cover("/img/blog/cover.svg"), "blog", "post");

        Assert.That(url, Is.EqualTo("https://example.com/og-images/blog-post.png"));
    }

    [Test]
    public void ForContentPageWithoutCardUsesTheSiteImageTest()
    {
        // Cards are off by default, and every page used to name one that did not exist.
        CreateFile("images", "social-card.png");
        var resolver = new OgImageResolver(SITE_URL, m_outputDir, "/images/social-card.png");

        Assert.That(resolver.ForContentPage(null, "blog", "post"), Is.EqualTo("https://example.com/images/social-card.png"));
    }

    [Test]
    public void ForContentPageWithNothingToShareIsEmptyTest()
    {
        var resolver = new OgImageResolver(SITE_URL, m_outputDir, "/images/social-card.png");

        Assert.That(resolver.ForContentPage(null, "blog", "post"), Is.Empty);
    }

    #endregion

    #region Featured Image Tests

    [Test]
    public void FromFeaturedImageAcceptsEveryRelativeFormTest()
    {
        CreateFile("img", "cover.jpg");
        var resolver = new OgImageResolver(SITE_URL + "/", m_outputDir);

        Assert.Multiple(() =>
        {
            Assert.That(resolver.FromFeaturedImage("/img/cover.jpg", "blog/post"), Is.EqualTo("https://example.com/img/cover.jpg"));
            Assert.That(resolver.FromFeaturedImage("img/cover.jpg", "blog/post"), Is.EqualTo("https://example.com/img/cover.jpg"));
            Assert.That(resolver.FromFeaturedImage("./img/cover.jpg", "blog/post"), Is.EqualTo("https://example.com/img/cover.jpg"));
            Assert.That(resolver.FromFeaturedImage("  /img/cover.jpg  ", "blog/post"), Is.EqualTo("https://example.com/img/cover.jpg"));
        });
    }

    [Test]
    public void FromFeaturedImageAcceptsEveryRasterFormatTest()
    {
        var resolver = new OgImageResolver(SITE_URL, m_outputDir);

        foreach (var name in new[] { "a.png", "b.jpg", "c.JPEG", "d.gif", "e.webp" })
        {
            CreateFile("img", name);
            Assert.That(resolver.FromFeaturedImage($"/img/{name}", "blog/post"),
                Is.EqualTo($"https://example.com/img/{name}"), name);
        }
    }

    [Test]
    public void FromFeaturedImageEscapesFileNameTest()
    {
        CreateFile("img", "my cover.png");
        var resolver = new OgImageResolver(SITE_URL, m_outputDir);

        Assert.Multiple(() =>
        {
            Assert.That(resolver.FromFeaturedImage("/img/my cover.png", "blog/post"),
                Is.EqualTo("https://example.com/img/my%20cover.png"));
            Assert.That(resolver.FromFeaturedImage("/img/my%20cover.png", "blog/post"),
                Is.EqualTo("https://example.com/img/my%20cover.png"));
        });
    }

    [Test]
    public void FromFeaturedImageKeepsQueryAndDropsFragmentTest()
    {
        CreateFile("img", "cover.png");
        var resolver = new OgImageResolver(SITE_URL, m_outputDir);

        Assert.Multiple(() =>
        {
            Assert.That(resolver.FromFeaturedImage("/img/cover.png?v=2", "blog/post"),
                Is.EqualTo("https://example.com/img/cover.png?v=2"));
            Assert.That(resolver.FromFeaturedImage("/img/cover.png?v=2#top", "blog/post"),
                Is.EqualTo("https://example.com/img/cover.png?v=2"));
            Assert.That(resolver.FromFeaturedImage("/img/cover.png#top", "blog/post"),
                Is.EqualTo("https://example.com/img/cover.png"));
        });
    }

    [Test]
    public void FromFeaturedImageKeepsExternalRasterUrlTest()
    {
        var resolver = new OgImageResolver(SITE_URL, m_outputDir);

        Assert.Multiple(() =>
        {
            Assert.That(resolver.FromFeaturedImage("https://cdn.example.org/covers/post.jpg", "blog/post"),
                Is.EqualTo("https://cdn.example.org/covers/post.jpg"));
            Assert.That(resolver.FromFeaturedImage("http://cdn.example.org/covers/post.png?w=1200", "blog/post"),
                Is.EqualTo("http://cdn.example.org/covers/post.png?w=1200"));
        });
    }

    [Test]
    public void FromFeaturedImageRejectsUnusableValuesTest()
    {
        CreateFile("secret.png");
        CreateFile("img", "folder.png", "inner.png");
        var resolver = new OgImageResolver(SITE_URL, Path.Combine(m_outputDir, "img"));

        Assert.Multiple(() =>
        {
            Assert.That(resolver.FromFeaturedImage(null, "blog/post"), Is.Null);
            Assert.That(resolver.FromFeaturedImage("", "blog/post"), Is.Null);
            Assert.That(resolver.FromFeaturedImage("/", "blog/post"), Is.Null);
            Assert.That(resolver.FromFeaturedImage("/../secret.png", "blog/post"), Is.Null);
            Assert.That(resolver.FromFeaturedImage("/folder.png", "blog/post"), Is.Null);
            Assert.That(resolver.FromFeaturedImage("https://cdn.example.org/covers/post.svg", "blog/post"), Is.Null);
            Assert.That(resolver.FromFeaturedImage("https://cdn.example.org/covers/", "blog/post"), Is.Null);
            Assert.That(resolver.FromFeaturedImage("ftp://cdn.example.org/covers/post.png", "blog/post"), Is.Null);
        });
    }

    #endregion

    #region Url Tests

    [Test]
    public void ForUrlMapsHomeAndTypedPagesTest()
    {
        CreateFile("og-images", "default.png");
        CreateFile("og-images", "blog-post.png");
        var resolver = new OgImageResolver(SITE_URL, m_outputDir);

        Assert.Multiple(() =>
        {
            Assert.That(resolver.ForUrl("https://example.com/"), Is.EqualTo("https://example.com/og-images/default.png"));
            Assert.That(resolver.ForUrl("https://example.com/blog/post/"), Is.EqualTo("https://example.com/og-images/blog-post.png"));
            Assert.That(resolver.ForUrl("https://example.com/blog/"), Is.EqualTo("https://example.com/og-images/default.png"));
        });
    }

    [Test]
    public void ForUrlWithoutCardsUsesTheSiteImageTest()
    {
        CreateFile("images", "social-card.png");
        var resolver = new OgImageResolver(SITE_URL, m_outputDir, "/images/social-card.png");

        Assert.Multiple(() =>
        {
            Assert.That(resolver.ForUrl("https://example.com/"), Is.EqualTo("https://example.com/images/social-card.png"));
            Assert.That(resolver.ForUrl("https://example.com/blog/"), Is.EqualTo("https://example.com/images/social-card.png"));
        });
    }

    [Test]
    public void ForUrlWithNothingToShareIsEmptyTest()
    {
        var resolver = new OgImageResolver(SITE_URL, m_outputDir);

        Assert.That(resolver.ForUrl("https://example.com/"), Is.Empty);
    }

    #endregion

    #region Static Page Tests

    [Test]
    public async Task StaticPageSharesExistingCoverTest()
    {
        CreateFile("img", "blog", "cover.png");
        var page = await GeneratePostAsync("featuredImage: '/img/blog/cover.png'");

        Assert.That(page, Does.Contain("<meta property=\"og:image\" content=\"https://example.com/img/blog/cover.png\" />"));
        Assert.That(page, Does.Not.Contain("og-images/blog-post.png"));
    }

    [Test]
    public async Task StaticPageWithMissingCoverSharesGeneratedCardTest()
    {
        CreateFile("og-images", "blog-post.png");
        var page = await GeneratePostAsync("featuredImage: '/img/blog/typo.png'");

        Assert.That(page, Does.Contain("<meta property=\"og:image\" content=\"https://example.com/og-images/blog-post.png\" />"));
    }

    #endregion

    #region Tools

    private static FrontmatterData Cover(string featuredImage)
    {
        return new FrontmatterData { Title = "Post", FeaturedImage = featuredImage };
    }

    private void CreateFile(params string[] pathSegments)
    {
        var path = Path.Combine([m_outputDir, .. pathSegments]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, [0x89, 0x50, 0x4E, 0x47]);
    }

    private async Task<string> GeneratePostAsync(string frontmatterLine)
    {
        File.WriteAllText(Path.Combine(m_outputDir, "index.html"), """
            <!DOCTYPE html>
            <html>
            <head><title>Template</title></head>
            <body><div id="app">Loading...</div></body>
            </html>
            """);

        var blogDir = Path.Combine(m_outputDir, "content", "blog");
        Directory.CreateDirectory(blogDir);
        File.WriteAllText(Path.Combine(blogDir, "2026-12-09-post.md"), $"""
            ---
            title: Post
            description: A post with a cover.
            publishDate: 2026-12-09
            {frontmatterLine}
            ---

            Body.
            """);

        var config = new GeneratorConfig { OutputPath = m_outputDir };
        var generator = new StaticPageGenerator(config, null, SITE_URL, "Test Site");
        await generator.GenerateAsync(new ContentIndex { Blog = ["2026-12-09-post.md"] });

        return await File.ReadAllTextAsync(Path.Combine(m_outputDir, "blog", "post", "index.html"));
    }

    #endregion
}
