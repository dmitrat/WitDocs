using System.Text.RegularExpressions;
using OutWit.Docs.Framework.Models;
using OutWit.Docs.Framework.Services;

namespace OutWit.Docs.Framework.Tests.Services;

/// <summary>
/// Tests for the table of contents against the rendered page: an entry has to name the
/// heading as the reader sees it and link to the id the heading really has.
/// </summary>
[TestFixture]
public class TableOfContentsTests
{
    #region Constants

    private const string MARKDOWN = """
        ## Use `theme.css` here

        ## Repeated

        ## Repeated

        ## C# & .NET: the *basics*

        ## `--siteName` and `--baseUrl`

        ## [A link](https://example.com) in it

        ## Шрифты

        ```markdown
        ## Not a heading
        ```

        ### Third level

        #### Fourth level
        """;

    #endregion

    #region Fields

    private MarkdownService m_service = null!;

    #endregion

    #region Initialization

    [SetUp]
    public void Setup()
    {
        m_service = new MarkdownService();
    }

    #endregion

    #region Tests

    [Test]
    public void EntriesLinkToTheIdsOfTheRenderedHeadingsTest()
    {
        var html = m_service.ToHtml(MARKDOWN);
        var ids = Regex.Matches(html, "<h[1-6] id=\"([^\"]*)\"").Select(match => match.Groups[1].Value);

        Assert.That(Flatten(m_service.ExtractTableOfContents(MARKDOWN)).Select(entry => entry.Id), Is.EqualTo(ids));
    }

    [Test]
    public void EntriesHaveTheTextOfTheHeadingsTest()
    {
        var titles = m_service.ExtractTableOfContents(MARKDOWN).Select(entry => entry.Title);

        Assert.That(titles, Is.EqualTo(new[]
        {
            "Use theme.css here", "Repeated", "Repeated", "C# & .NET: the basics",
            "--siteName and --baseUrl", "A link in it", "Шрифты"
        }));
    }

    [Test]
    public void DepthLimitsTheLevelsTest()
    {
        var levels = Flatten(m_service.ExtractTableOfContents(MARKDOWN, 3)).Select(entry => entry.Level).Distinct();

        Assert.That(levels, Is.EqualTo(new[] { 2, 3 }));
    }

    #endregion

    #region Tools

    private static IEnumerable<TocEntry> Flatten(IEnumerable<TocEntry> entries)
    {
        return entries.SelectMany(entry => Flatten(entry.Children).Prepend(entry));
    }

    #endregion
}
