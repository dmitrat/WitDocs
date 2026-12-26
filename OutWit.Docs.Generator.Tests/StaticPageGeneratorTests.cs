using NUnit.Framework;
using OutWit.Docs.Framework.Configuration;
using OutWit.Docs.Framework.Content;
using OutWit.Docs.Generator.Commands;
using OutWit.Docs.Generator.Services;

namespace OutWit.Docs.Generator.Tests;

/// <summary>
/// Tests for StaticPageGenerator service.
/// </summary>
[TestFixture]
public class StaticPageGeneratorTests
{
    #region Tests

    [Test]
    public async Task GenerateAsyncSkipsIfNoTemplateTest()
    {
        // Arrange
        var tempDir = CreateTempDirectory();
        var config = new GeneratorConfig { OutputPath = tempDir };
        var generator = new StaticPageGenerator(config, null, "https://example.com", "Test Site");
        var index = new ContentIndex { Blog = ["test.md"] };

        try
        {
            // Act - should not throw, just skip
            await generator.GenerateAsync(index);

            // Assert - no pages generated without index.html template
            var blogDir = Path.Combine(tempDir, "blog");
            // blog dir may exist from index page but no post subdirectory
            Assert.That(Directory.Exists(Path.Combine(tempDir, "blog", "test")), Is.False);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncCreatesStaticHtmlPagesTest()
    {
        // Arrange
        var tempDir = CreateTempDirectory();

        // Create template
        CreateTemplate(tempDir);

        // Create blog post in content directory
        SetupContentDirectory(tempDir, "blog", "2024-01-15-test-post.md", """
            ---
            title: Test Blog Post
            description: Test description
            publishDate: 2024-01-15
            ---
            
            # Hello World
            This is test content.
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var generator = new StaticPageGenerator(config, null, "https://example.com", "Test Site");
        var index = new ContentIndex { Blog = ["2024-01-15-test-post.md"] };

        try
        {
            // Act
            await generator.GenerateAsync(index);

            // Assert
            var outputPath = Path.Combine(tempDir, "blog", "test-post", "index.html");
            Assert.That(File.Exists(outputPath), Is.True);

            var content = await File.ReadAllTextAsync(outputPath);
            Assert.That(content, Does.Contain("Test Blog Post"));
            Assert.That(content, Does.Contain("og:title"));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncKeepsAComponentShownAsAnExampleTest()
    {
        // Arrange - a page about the component syntax: the one in the code block is the
        // subject of the page, the one outside it is a component and has no static form.
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);
        SetupContentDirectory(tempDir, "docs", "01-components.md", """
            ---
            title: Components
            ---

            [[YouTube videoId="shown"]]

            ```markdown
            [[YouTube videoId="example"]]
            ```
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var generator = new StaticPageGenerator(config, null, "https://example.com", "Test Site");
        var index = new ContentIndex { Docs = ["01-components.md"] };

        try
        {
            // Act
            await generator.GenerateAsync(index);

            // Assert
            var content = await File.ReadAllTextAsync(Path.Combine(tempDir, "docs", "components", "index.html"));
            Assert.That(content, Does.Contain("[[YouTube videoId=&quot;example&quot;]]"));
            Assert.That(content, Does.Not.Contain("shown"));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncContentPageReferencesFolderNamedOgImageTest()
    {
        // Arrange — a "projects" content page lives at the singular route /project/{slug}/,
        // but OgImageGenerator names its file after the (plural) folder: projects-{slug}.png.
        // The page must reference that folder-named file, not project-{slug}.png (which the
        // singular canonical URL would otherwise imply and which does not exist).
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);
        SetupContentDirectory(tempDir, "projects", "03-omnibus-cloud.md", """
            ---
            title: OmnibusCloud
            summary: A crowdcomputing platform.
            ---

            # OmnibusCloud
            Body.
            """);
        CreateCard(tempDir, "projects-omnibus-cloud.png");

        var config = new GeneratorConfig { OutputPath = tempDir };
        var generator = new StaticPageGenerator(config, null, "https://example.com", "Test Site");
        var index = new ContentIndex { Projects = ["03-omnibus-cloud.md"] };

        try
        {
            // Act
            await generator.GenerateAsync(index);

            // Assert — the page sits at the singular route but points at the folder-named image
            var page = await File.ReadAllTextAsync(Path.Combine(tempDir, "project", "omnibus-cloud", "index.html"));
            Assert.That(page, Does.Contain("https://example.com/project/omnibus-cloud/")); // canonical (singular)
            Assert.That(page, Does.Contain("https://example.com/og-images/projects-omnibus-cloud.png"));
            Assert.That(page, Does.Not.Contain("/og-images/project-omnibus-cloud.png"));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncGeneratesIndexPagesTest()
    {
        // Arrange
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var generator = new StaticPageGenerator(config, null, "https://example.com", "Test Site");
        var index = new ContentIndex();

        try
        {
            // Act
            await generator.GenerateAsync(index);

            // Assert - home + always-present form pages are created even with no content
            Assert.That(File.Exists(Path.Combine(tempDir, "index.html")), Is.True);
            Assert.That(File.Exists(Path.Combine(tempDir, "contact", "index.html")), Is.True);
            Assert.That(File.Exists(Path.Combine(tempDir, "search", "index.html")), Is.True);

            // Content list pages are only generated when content exists
            Assert.That(File.Exists(Path.Combine(tempDir, "blog", "index.html")), Is.False);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncPrerendersHomePageContentTest()
    {
        // Arrange
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);
        SetupContentDirectory(tempDir, "projects", "01-my-project.md", """
            ---
            title: My Project
            summary: A neat project.
            ---

            # My Project
            Body.
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var generator = new StaticPageGenerator(config, null, "https://example.com", "Test Site");
        var index = new ContentIndex { Projects = ["01-my-project.md"] };

        try
        {
            // Act
            await generator.GenerateAsync(index);

            // Assert - the home page (root index.html) now contains real, crawlable content
            var home = await File.ReadAllTextAsync(Path.Combine(tempDir, "index.html"));
            Assert.That(home, Does.Contain("My Project"));
            Assert.That(home, Does.Contain("/project/my-project/")); // final 200 URL (trailing slash)
            // Blazor bootstrap must still be present so the SPA can hydrate
            Assert.That(home, Does.Contain("id=\"app\""));
            // Uses the framework's card markup so it is styled (no flash of an
            // unstyled list before hydration).
            Assert.That(home, Does.Contain("projects-list"));
            Assert.That(home, Does.Contain("content-card"));
            Assert.That(home, Does.Not.Contain("content-list__items"));
            // Pre-rendered content sits in a hidden block (crawlers read it from
            // source; users see the template's loading indicator then the SPA) —
            // no flash of unstyled content.
            Assert.That(home, Does.Contain("ssg-prerender"));
            Assert.That(home, Does.Contain("Loading...")); // template spinner preserved
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncLandingSectionPutsLeadPageAtRootTest()
    {
        // Arrange — a landing section: the lead (first) page should live at the
        // short route itself (/vision/), the rest at /vision/{slug}/, and there
        // should be NO /vision/{lead-slug}/ and NO listing root.
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);
        SetupContentDirectory(tempDir, "vision", "01-the-ultracomputer.md", """
            ---
            title: The Ultracomputer
            description: Lead.
            ---

            # The Ultracomputer
            Lead body.
            """);
        SetupContentDirectory(tempDir, "vision", "02-roadmap.md", """
            ---
            title: Roadmap
            description: Second.
            ---

            # Roadmap
            Second body.
            """);

        var siteConfig = new SiteConfig
        {
            ContentSections =
            [
                new ContentSectionConfig { Folder = "vision", Route = "vision", LandingPage = true }
            ]
        };
        CreateCard(tempDir, "vision-the-ultracomputer.png");
        var config = new GeneratorConfig { OutputPath = tempDir };
        var generator = new StaticPageGenerator(config, siteConfig, "https://example.com", "Test Site");
        var index = new ContentIndex
        {
            Sections = { ["vision"] = ["01-the-ultracomputer.md", "02-roadmap.md"] }
        };

        try
        {
            // Act
            await generator.GenerateAsync(index);

            // Assert — lead page is at the section root, carrying its real content
            var root = Path.Combine(tempDir, "vision", "index.html");
            Assert.That(File.Exists(root), Is.True);
            var rootHtml = await File.ReadAllTextAsync(root);
            Assert.That(rootHtml, Does.Contain("The Ultracomputer"));
            Assert.That(rootHtml, Does.Contain("https://example.com/vision/")); // canonical

            // og:image points to the lead page's own image ({folder}-{slug}), not the
            // default — even though its canonical URL has a single path segment.
            Assert.That(rootHtml, Does.Contain("https://example.com/og-images/vision-the-ultracomputer.png"));

            // Lead page is NOT duplicated under /vision/{lead-slug}/
            Assert.That(File.Exists(Path.Combine(tempDir, "vision", "the-ultracomputer", "index.html")), Is.False);

            // Remaining page keeps /vision/{slug}/
            Assert.That(File.Exists(Path.Combine(tempDir, "vision", "roadmap", "index.html")), Is.True);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public void ReplaceAppContentHandlesNestedDivsTest()
    {
        // Arrange - a realistic template whose #app contains a nested loading <div>
        var tempDir = CreateTempDirectory();
        File.WriteAllText(Path.Combine(tempDir, "index.html"), """
            <!DOCTYPE html>
            <html>
            <head><title>Template</title></head>
            <body>
              <div id="app">
                <div class="loading"><span>Loading...</span></div>
              </div>
              <script src="_framework/blazor.webassembly.js"></script>
            </body>
            </html>
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var generator = new StaticPageGenerator(config, null, "https://example.com", "Test Site");

        try
        {
            // Act
            generator.GenerateAsync(new ContentIndex()).GetAwaiter().GetResult();

            // Assert - no orphaned </div> after the script (which the old non-greedy regex produced)
            var home = File.ReadAllText(Path.Combine(tempDir, "index.html"));
            var scriptIdx = home.IndexOf("blazor.webassembly.js", StringComparison.Ordinal);
            Assert.That(scriptIdx, Is.GreaterThan(0));
            var afterScript = home[scriptIdx..];
            Assert.That(afterScript, Does.Not.Contain("</div>"));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncInjectsAnalyticsSnippetWhenConfiguredTest()
    {
        // Arrange
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);
        SetupContentDirectory(tempDir, "blog", "2024-01-15-test-post.md", """
            ---
            title: Test Blog Post
            description: Test description
            publishDate: 2024-01-15
            ---

            # Hello World
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var siteConfig = new SiteConfig
        {
            Analytics = new AnalyticsConfig
            {
                ScriptUrl = "https://stats.example.com/u.js",
                WebsiteId = "abc-123",
                Domains = "example.com"
            }
        };
        var generator = new StaticPageGenerator(config, siteConfig, "https://example.com", "Test Site");
        var index = new ContentIndex { Blog = ["2024-01-15-test-post.md"] };

        try
        {
            // Act
            await generator.GenerateAsync(index);

            // Assert
            var content = await File.ReadAllTextAsync(Path.Combine(tempDir, "blog", "test-post", "index.html"));
            Assert.That(content, Does.Contain("<!-- Analytics (SSG) -->"));
            Assert.That(content, Does.Contain("src=\"https://stats.example.com/u.js\""));
            Assert.That(content, Does.Contain("data-website-id=\"abc-123\""));
            Assert.That(content, Does.Contain("data-domains=\"example.com\""));
            Assert.That(content, Does.Contain("data-exclude-search=\"true\""));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncOmitsAnalyticsSnippetWhenNotConfiguredTest()
    {
        // Arrange
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);
        SetupContentDirectory(tempDir, "blog", "2024-01-15-test-post.md", """
            ---
            title: Test Blog Post
            description: Test description
            publishDate: 2024-01-15
            ---

            # Hello World
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var generator = new StaticPageGenerator(config, new SiteConfig(), "https://example.com", "Test Site");
        var index = new ContentIndex { Blog = ["2024-01-15-test-post.md"] };

        try
        {
            // Act
            await generator.GenerateAsync(index);

            // Assert — default AnalyticsConfig (no ScriptUrl) must inject nothing
            var content = await File.ReadAllTextAsync(Path.Combine(tempDir, "blog", "test-post", "index.html"));
            Assert.That(content, Does.Not.Contain("<!-- Analytics (SSG) -->"));
            Assert.That(content, Does.Not.Contain("data-website-id"));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    #endregion

    #region Tools

    [Test]
    public async Task GenerateAsyncTwiceLeavesTheHomePageUnchangedTest()
    {
        // The template is read from the output directory's own index.html and the home
        // page is written back to it, so the second run reads the first run's output.
        // Taking its app inner verbatim made the whole previous injection the new
        // loading indicator, and every run nested another copy of the home page inside
        // the last: witdatabase.io reached 11 nested copies and 45KB from a 2.6KB shell.
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);
        SetupContentDirectory(tempDir, "blog", "2024-01-15-test-post.md", """
            ---
            title: Test Blog Post
            description: Test description
            publishDate: 2024-01-15
            ---

            # Hello World
            Body.
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var index = new ContentIndex { Blog = ["2024-01-15-test-post.md"] };
        var home = Path.Combine(tempDir, "index.html");

        try
        {
            await new StaticPageGenerator(config, null, "https://example.com", "Test Site").GenerateAsync(index);
            var afterFirst = await File.ReadAllTextAsync(home);

            await new StaticPageGenerator(config, null, "https://example.com", "Test Site").GenerateAsync(index);
            var afterSecond = await File.ReadAllTextAsync(home);

            Assert.That(afterSecond, Is.EqualTo(afterFirst),
                "Generating twice must produce the same home page, not nest the previous one inside it.");
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncTwiceKeepsEachPagesOwnHeadTest()
    {
        // The second run reads the home page the first one wrote. Its Open Graph block was
        // taken for one already in place, and every page came out with the home page's
        // canonical: a site published twice from one folder told search engines that all
        // its pages are copies of the home page.
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);
        SetupContentDirectory(tempDir, "blog", "2024-01-15-test-post.md", """
            ---
            title: Test Blog Post
            description: Test description
            publishDate: 2024-01-15
            ---

            Body.
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var index = new ContentIndex { Blog = ["2024-01-15-test-post.md"] };
        var home = Path.Combine(tempDir, "index.html");
        var post = Path.Combine(tempDir, "blog", "test-post", "index.html");

        try
        {
            await new StaticPageGenerator(config, AnalyticsSite("first"), "https://example.com", "Test Site").GenerateAsync(index);
            var homeAfterFirst = await File.ReadAllTextAsync(home);
            var postAfterFirst = await File.ReadAllTextAsync(post);

            await new StaticPageGenerator(config, AnalyticsSite("first"), "https://example.com", "Test Site").GenerateAsync(index);

            Assert.That(postAfterFirst, Does.Contain("<link rel=\"canonical\" href=\"https://example.com/blog/test-post/\" />"));
            Assert.That(await File.ReadAllTextAsync(home), Is.EqualTo(homeAfterFirst));
            Assert.That(await File.ReadAllTextAsync(post), Is.EqualTo(postAfterFirst));

            // A changed setting reaches the pages too, instead of the snippet of the last run.
            await new StaticPageGenerator(config, AnalyticsSite("second"), "https://example.com", "Test Site").GenerateAsync(index);
            var postAfterChange = await File.ReadAllTextAsync(post);

            Assert.That(postAfterChange, Is.EqualTo(postAfterFirst.Replace("\"first\"", "\"second\"")));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncRepeatedRunsKeepOnePrerenderBlockTest()
    {
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);
        SetupContentDirectory(tempDir, "blog", "2024-01-15-test-post.md", """
            ---
            title: Test Blog Post
            description: Test description
            publishDate: 2024-01-15
            ---

            # Hello World
            Body.
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var index = new ContentIndex { Blog = ["2024-01-15-test-post.md"] };
        var home = Path.Combine(tempDir, "index.html");

        try
        {
            for (var run = 0; run < 4; run++)
                await new StaticPageGenerator(config, null, "https://example.com", "Test Site").GenerateAsync(index);

            var html = await File.ReadAllTextAsync(home);

            Assert.That(Occurrences(html, "class=\"ssg-prerender\""), Is.EqualTo(1));
            Assert.That(Occurrences(html, "class=\"ssg-loading\""), Is.EqualTo(1));

            // The template's own indicator has to survive: it is what a reader with
            // JavaScript sees while Blazor boots.
            Assert.That(html, Does.Contain("Loading..."));
            Assert.That(Occurrences(html, "Loading..."), Is.EqualTo(1));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncRecoversAnAlreadyNestedTemplateTest()
    {
        // A site whose index.html was committed after several local builds carries the
        // nesting already. The next run has to unwrap it rather than add to it.
        var tempDir = CreateTempDirectory();
        File.WriteAllText(Path.Combine(tempDir, "index.html"), """
            <!DOCTYPE html>
            <html>
            <head><title>Template</title></head>
            <body><div id="app">
                <div class="ssg-prerender"><p>stale home page</p></div>
                <div class="ssg-loading" style="display:none">
                <div class="ssg-prerender"><p>older home page</p></div>
                <div class="ssg-loading" style="display:none">Loading...</div>
                </div>
            </div></body>
            </html>
            """);

        SetupContentDirectory(tempDir, "blog", "2024-01-15-test-post.md", """
            ---
            title: Test Blog Post
            description: Test description
            publishDate: 2024-01-15
            ---

            # Hello World
            Body.
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var index = new ContentIndex { Blog = ["2024-01-15-test-post.md"] };

        try
        {
            await new StaticPageGenerator(config, null, "https://example.com", "Test Site").GenerateAsync(index);

            var html = await File.ReadAllTextAsync(Path.Combine(tempDir, "index.html"));

            Assert.That(Occurrences(html, "class=\"ssg-prerender\""), Is.EqualTo(1));
            Assert.That(html, Does.Not.Contain("stale home page"));
            Assert.That(html, Does.Not.Contain("older home page"));
            Assert.That(html, Does.Contain("Loading..."));

            // A file written by 2.4.1 or earlier holds the indicator in a hidden div;
            // it comes back in the script holder, and the div is gone.
            Assert.That(html, Does.Not.Contain("<div class=\"ssg-loading\""));
            Assert.That(Occurrences(html, "<script type=\"text/html\" class=\"ssg-loading\">"), Is.EqualTo(1));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncKeepsTheLoadingIndicatorOutOfThePageTextTest()
    {
        // A reader that takes the page's text without applying CSS saw the indicator
        // of the hidden div and ended every page with "Loading...". Held in a script
        // element, it is dropped by every text extractor and inserted by the page's
        // own script only when JavaScript runs.
        var tempDir = CreateTempDirectory();
        CreateTemplate(tempDir);
        SetupContentDirectory(tempDir, "blog", "2024-01-15-test-post.md", """
            ---
            title: Test Blog Post
            description: Test description
            publishDate: 2024-01-15
            ---

            # Hello World
            Body.
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var index = new ContentIndex { Blog = ["2024-01-15-test-post.md"] };

        try
        {
            await new StaticPageGenerator(config, null, "https://example.com", "Test Site").GenerateAsync(index);

            foreach (var page in new[] { "index.html", Path.Combine("blog", "test-post", "index.html") })
            {
                var html = await File.ReadAllTextAsync(Path.Combine(tempDir, page));

                Assert.That(WithoutScripts(html), Does.Not.Contain("Loading..."), page);
                Assert.That(html, Does.Contain("<script type=\"text/html\" class=\"ssg-loading\">\nLoading...\n"), page);
                Assert.That(html, Does.Contain("insertAdjacentHTML('afterend',s.textContent)"), page);
            }
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task GenerateAsyncHoldsAnIndicatorThatCarriesItsOwnScriptTest()
    {
        // Inside a script element the first "</script" ends it whatever its type, so an
        // indicator with a script of its own has to be escaped in the holder, and
        // recovered unescaped on the next run.
        var tempDir = CreateTempDirectory();
        File.WriteAllText(Path.Combine(tempDir, "index.html"), """
            <!DOCTYPE html>
            <html>
            <head><title>Template</title></head>
            <body><div id="app"><script>window.booting = true;</script>Loading...</div></body>
            </html>
            """);
        SetupContentDirectory(tempDir, "blog", "2024-01-15-test-post.md", """
            ---
            title: Test Blog Post
            description: Test description
            publishDate: 2024-01-15
            ---

            # Hello World
            Body.
            """);

        var config = new GeneratorConfig { OutputPath = tempDir };
        var index = new ContentIndex { Blog = ["2024-01-15-test-post.md"] };
        var home = Path.Combine(tempDir, "index.html");

        try
        {
            await new StaticPageGenerator(config, null, "https://example.com", "Test Site").GenerateAsync(index);
            var afterFirst = await File.ReadAllTextAsync(home);

            await new StaticPageGenerator(config, null, "https://example.com", "Test Site").GenerateAsync(index);
            var afterSecond = await File.ReadAllTextAsync(home);

            Assert.That(afterFirst, Does.Contain("<script>window.booting = true;<\\/script>Loading..."));
            Assert.That(WithoutScripts(afterFirst), Does.Not.Contain("Loading..."));
            Assert.That(afterSecond, Is.EqualTo(afterFirst));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    /// <summary>
    /// The page as a reader that drops script elements sees it, which is what every text
    /// extractor does before taking the text.
    /// </summary>
    private static string WithoutScripts(string html)
    {
        return System.Text.RegularExpressions.Regex.Replace(html, @"<script\b[^>]*>.*?</script\s*>", "",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
    }

    private static SiteConfig AnalyticsSite(string websiteId)
    {
        return new SiteConfig
        {
            Analytics = new AnalyticsConfig
            {
                ScriptUrl = "https://stats.example.com/u.js",
                WebsiteId = websiteId
            }
        };
    }

    private static int Occurrences(string text, string needle)
    {
        var count = 0;
        for (var i = text.IndexOf(needle, StringComparison.Ordinal); i >= 0;
             i = text.IndexOf(needle, i + needle.Length, StringComparison.Ordinal))
            count++;

        return count;
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "OutWit.Test." + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(path);
        return path;
    }

    private static void CreateTemplate(string rootDir)
    {
        File.WriteAllText(Path.Combine(rootDir, "index.html"), """
            <!DOCTYPE html>
            <html>
            <head><title>Template</title></head>
            <body><div id="app">Loading...</div></body>
            </html>
            """);
    }

    private static void CreateCard(string dir, string fileName)
    {
        Directory.CreateDirectory(Path.Combine(dir, "og-images"));
        File.WriteAllBytes(Path.Combine(dir, "og-images", fileName), [0x89, 0x50, 0x4E, 0x47]);
    }

    private static void SetupContentDirectory(string rootDir, string folder, string filename, string content)
    {
        var dir = Path.Combine(rootDir, "content", folder);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, filename), content);
    }

    #endregion
}
