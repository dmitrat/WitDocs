using OutWit.Docs.Framework.Services;

namespace OutWit.Docs.Framework.Tests.Services;

/// <summary>
/// Tests for the site's own markup shown as an example: inside a code block or inline
/// code it has to reach the reader as written.
/// </summary>
[TestFixture]
public class ContentParserCodeTests
{
    #region Constants

    private const string FENCED = """
        Before.

        ```markdown
        [[YouTube videoId="abc"]]

        [[Note type="warning"]]
        Text.
        [[/Note]]
        ```

        After.
        """;

    #endregion

    #region Fields

    private ContentParser m_parser = null!;

    #endregion

    #region Initialization

    [SetUp]
    public void Setup()
    {
        m_parser = new ContentParser();
    }

    #endregion

    #region Component Tests

    [Test]
    public void TransformLeavesAComponentInACodeBlockTest()
    {
        var (content, components) = m_parser.Transform(FENCED);

        Assert.That(components, Is.Empty);
        Assert.That(content, Is.EqualTo(FENCED));
    }

    [Test]
    public void StripLeavesAComponentInACodeBlockTest()
    {
        Assert.That(m_parser.StripComponentsForStaticHtml(FENCED), Is.EqualTo(FENCED));
    }

    [Test]
    public void TransformLeavesAComponentInInlineCodeTest()
    {
        const string INPUT = "Write `[[Svg Src=\"./a.svg\"]]` in the text.";

        var (content, components) = m_parser.Transform(INPUT);

        Assert.That(components, Is.Empty);
        Assert.That(content, Is.EqualTo(INPUT));
    }

    [Test]
    public void TransformTakesTheComponentBesideTheExampleTest()
    {
        var input = "[[YouTube videoId=\"first\"]]\n\n" + FENCED + "\n\n[[YouTube videoId=\"last\"]]\n";

        var (content, components) = m_parser.Transform(input);

        Assert.That(components.Select(component => component.Parameters["videoId"]), Is.EqualTo(new[] { "first", "last" }));
        Assert.That(content, Does.StartWith("<!--component:"));
        Assert.That(content, Does.Contain("[[YouTube videoId=\"abc\"]]"));
        Assert.That(content, Does.Not.Contain("videoId=\"first\"").And.Not.Contain("videoId=\"last\""));
    }

    [Test]
    public void BlockComponentKeepsTheCodeInItsContentTest()
    {
        const string INPUT = "[[Note]]\nRun `dotnet run`:\n\n```bash\ndotnet run\n```\n[[/Note]]";

        var components = m_parser.ExtractComponents(INPUT);

        Assert.That(components, Has.Count.EqualTo(1));
        Assert.That(components[0].OriginalText, Is.EqualTo(INPUT));
        Assert.That(components[0].InnerContent, Is.EqualTo("Run `dotnet run`:\n\n```bash\ndotnet run\n```"));
    }

    #endregion

    #region Import Tests

    [Test]
    public void RemoveImportStatementsLeavesAnImportInACodeBlockTest()
    {
        const string INPUT = "import Page from './page.astro';\n\nText.\n\n```js\nimport { a } from './a.js';\na();\n```\n";

        var result = m_parser.RemoveImportStatements(INPUT);

        Assert.That(result, Does.Not.Contain("page.astro"));
        Assert.That(result, Does.Contain("```js\nimport { a } from './a.js';\na();\n```"));
    }

    #endregion
}
