using NUnit.Framework;
using OutWit.Docs.Generator.Services;

namespace OutWit.Docs.Generator.Tests;

/// <summary>
/// Tests for ContentHelpers utility class.
/// </summary>
[TestFixture]
public class ContentHelpersTests
{
    #region ExtractFrontmatter Tests

    [Test]
    public void ExtractFrontmatterParsesYamlCorrectlyTest()
    {
        // Arrange
        var markdown = """
            ---
            title: Test Title
            description: Test Description
            tags: [tag1, tag2]
            ---
            
            # Content
            This is the body.
            """;

        // Act
        var (frontmatter, content) = ContentHelpers.ExtractFrontmatter(markdown);

        // Assert
        Assert.That(frontmatter, Is.Not.Null);
        Assert.That(frontmatter!.Title, Is.EqualTo("Test Title"));
        Assert.That(frontmatter.Description, Is.EqualTo("Test Description"));
        Assert.That(frontmatter.Tags, Has.Count.EqualTo(2));
        Assert.That(content, Does.Contain("# Content"));
    }

    [Test]
    public void ExtractFrontmatterReturnsNullForNoFrontmatterTest()
    {
        // Arrange
        var markdown = "# Just Content\nNo frontmatter here.";

        // Act
        var (frontmatter, content) = ContentHelpers.ExtractFrontmatter(markdown);

        // Assert
        Assert.That(frontmatter, Is.Null);
        Assert.That(content, Is.EqualTo(markdown));
    }

    [Test]
    public void ExtractFrontmatterHandlesMalformedYamlTest()
    {
        // Arrange
        var markdown = """
            ---
            title: [invalid: yaml: format
            ---
            
            Content
            """;

        // Act
        var (frontmatter, content) = ContentHelpers.ExtractFrontmatter(markdown);

        // Assert - should return null for malformed YAML
        Assert.That(frontmatter, Is.Null);
    }

    #endregion

    #region GetSlugFromPath Tests

    [Test]
    public void GetSlugFromPathRemovesDatePrefixTest()
    {
        // Arrange
        var path = "2024-01-15-my-blog-post.md";

        // Act
        var slug = ContentHelpers.GetSlugFromPath(path);

        // Assert
        Assert.That(slug, Is.EqualTo("my-blog-post"));
    }

    [Test]
    public void GetSlugFromPathRemovesOrderPrefixTest()
    {
        // Arrange
        var path = "01-introduction.md";

        // Act
        var slug = ContentHelpers.GetSlugFromPath(path);

        // Assert
        Assert.That(slug, Is.EqualTo("introduction"));
    }

    [Test]
    public void GetSlugFromPathHandlesIndexMdTest()
    {
        // Arrange
        var path = Path.Combine("01-project", "index.md");

        // Act
        var slug = ContentHelpers.GetSlugFromPath(path);

        // Assert
        Assert.That(slug, Is.EqualTo("project"));
    }

    [Test]
    public void GetSlugFromPathHandlesSimpleFilenameTest()
    {
        // Arrange
        var path = "about.md";

        // Act
        var slug = ContentHelpers.GetSlugFromPath(path);

        // Assert
        Assert.That(slug, Is.EqualTo("about"));
    }

    #endregion

    #region EscapeHtml Tests

    [Test]
    public void EscapeHtmlEscapesSpecialCharactersTest()
    {
        // Arrange
        var text = "<script>alert('XSS')</script> & \"quotes\"";

        // Act
        var escaped = ContentHelpers.EscapeHtml(text);

        // Assert
        Assert.That(escaped, Does.Contain("&lt;"));
        Assert.That(escaped, Does.Contain("&gt;"));
        Assert.That(escaped, Does.Contain("&amp;"));
        Assert.That(escaped, Does.Contain("&quot;"));
        Assert.That(escaped, Does.Not.Contain("<script>"));
    }

    [Test]
    public void EscapeXmlEscapesApostropheTest()
    {
        // Arrange
        var text = "It's a test";

        // Act
        var escaped = ContentHelpers.EscapeXml(text);

        // Assert
        Assert.That(escaped, Does.Contain("&apos;"));
    }

    #endregion

    #region TruncateText Tests

    [Test]
    public void TruncateTextLimitsLengthTest()
    {
        // Arrange
        var text = "This is a long text that should be truncated because it exceeds the limit";

        // Act
        var truncated = ContentHelpers.TruncateText(text, 20);

        // Assert
        Assert.That(truncated, Has.Length.EqualTo(23)); // 20 + "..."
        Assert.That(truncated, Does.EndWith("..."));
    }

    [Test]
    public void TruncateTextReturnsSameIfShortTest()
    {
        // Arrange
        var text = "Short text";

        // Act
        var result = ContentHelpers.TruncateText(text, 100);

        // Assert
        Assert.That(result, Is.EqualTo(text));
    }

    #endregion

    #region ExtractPlainText Tests

    [Test]
    public void ExtractPlainTextRemovesMarkdownSyntaxTest()
    {
        // Arrange
        var markdown = "# Header\n\n**Bold** and *italic* and [link](url)";

        // Act
        var plainText = ContentHelpers.ExtractPlainText(markdown);

        // Assert
        Assert.That(plainText, Does.Not.Contain("#"));
        Assert.That(plainText, Does.Not.Contain("**"));
        Assert.That(plainText, Does.Not.Contain("["));
        Assert.That(plainText, Does.Contain("Header"));
        Assert.That(plainText, Does.Contain("Bold"));
    }

    [TestCase("A hybrid post-quantum key exchange (P-384 + ML-KEM-1024), for C# services.")]
    [TestCase("Set max_concurrent_requests to ~10; it is > 1 by default!")]
    [TestCase("Cut at 2 * 3 = 6, see section #4 [draft].")]
    public void ExtractPlainTextKeepsPunctuationThatIsNotMarkupTest(string text)
    {
        Assert.That(ContentHelpers.ExtractPlainText(text), Is.EqualTo(text));
    }

    [Test]
    public void ExtractPlainTextKeepsLinkTextAndDropsAddressTest()
    {
        var plainText = ContentHelpers.ExtractPlainText("See the [upgrade guide](/reference/upgrading/) and ![a diagram](./images/d.svg).");

        Assert.That(plainText, Is.EqualTo("See the upgrade guide and a diagram."));
    }

    [Test]
    public void ExtractPlainTextKeepsCodeAsWrittenTest()
    {
        var markdown = "Call `GetService<T>()`:\n\n```csharp\n// C# client\nvar list = new List<string>();\nint x = a[0] * 2;\n```\n";

        var plainText = ContentHelpers.ExtractPlainText(markdown);

        Assert.That(plainText, Does.Contain("Call GetService<T>():"));
        Assert.That(plainText, Does.Contain("// C# client var list = new List<string>(); int x = a[0] * 2;"));
        Assert.That(plainText, Does.Not.Contain("`"));
    }

    [Test]
    public void ExtractPlainTextKeepsTextBetweenHorizontalRulesTest()
    {
        var markdown = "First part.\n\n---\n\nMiddle part.\n\n---\n\nLast part.";

        Assert.That(ContentHelpers.ExtractPlainText(markdown), Is.EqualTo("First part. Middle part. Last part."));
    }

    [Test]
    public void ExtractPlainTextRemovesFrontmatterTest()
    {
        var markdown = "---\r\ntitle: 'Secret title'\r\n---\r\n\r\nBody text.";

        Assert.That(ContentHelpers.ExtractPlainText(markdown), Is.EqualTo("Body text."));
    }

    [Test]
    public void ExtractPlainTextSeparatesBlocksAndTableCellsTest()
    {
        var markdown = "## Suites\n\n| Suite | Use |\n|---|---|\n| `X25519MLKEM768` | Lighter |\n\n- one\n- two\n\n> quoted\n";

        Assert.That(ContentHelpers.ExtractPlainText(markdown),
            Is.EqualTo("Suites Suite Use X25519MLKEM768 Lighter one two quoted"));
    }

    [Test]
    public void ExtractPlainTextDropsHtmlTagsTest()
    {
        var markdown = "<div class=\"note\">\nInside a block\n</div>\n\nAn <strong>inline</strong> tag &amp; an entity.";

        Assert.That(ContentHelpers.ExtractPlainText(markdown), Is.EqualTo("Inside a block An inline tag & an entity."));
    }

    [Test]
    public void ExtractPlainTextUnwrapsComponentsTest()
    {
        var markdown = "Before.\n\n[[Svg Src=\"./images/a-b.svg\" Alt=\"The handshake\"]]\n\nAfter.";

        var plainText = ContentHelpers.ExtractPlainText(markdown);

        Assert.That(plainText, Does.Contain("The handshake"));
        Assert.That(plainText, Does.Not.Contain("[["));
        Assert.That(plainText, Does.Not.Contain("]]"));
    }

    [TestCase("")]
    [TestCase("   \n ")]
    public void ExtractPlainTextOfNothingIsEmptyTest(string markdown)
    {
        Assert.That(ContentHelpers.ExtractPlainText(markdown), Is.Empty);
    }

    #endregion
}
