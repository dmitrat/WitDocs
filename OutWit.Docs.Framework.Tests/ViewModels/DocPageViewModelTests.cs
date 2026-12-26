using System.Net;
using System.Text;
using OutWit.Docs.Framework.Models;
using OutWit.Docs.Framework.Services;
using OutWit.Docs.Framework.ViewModels.Pages;

namespace OutWit.Docs.Framework.Tests.ViewModels;

/// <summary>
/// Tests for the links between documentation pages, for a page opened by its address.
/// </summary>
[TestFixture]
public class DocPageViewModelTests
{
    #region Constants

    private const string METADATA = """
        {"blog":[],"projects":[],"articles":[],"features":[],"sections":{},
         "docs":[{"slug":"intro","title":"Intro","order":1},
                 {"slug":"setup","title":"Setup","order":2},
                 {"slug":"usage","title":"Usage","order":3}]}
        """;

    private const string EMPTY_METADATA =
        """{"blog":[],"projects":[],"articles":[],"docs":[],"features":[],"sections":{}}""";

    #endregion

    #region Tests

    [TestCase(METADATA)]
    [TestCase(EMPTY_METADATA)]
    public async Task PageInTheMiddleHasBothLinksTest(string metadata)
    {
        var doc = await LoadAsync("setup", metadata);

        Assert.That(doc!.PreviousPage!.Is(new DocNavLink { Slug = "intro", Title = "Intro" }), Is.True);
        Assert.That(doc.NextPage!.Is(new DocNavLink { Slug = "usage", Title = "Usage" }), Is.True);
    }

    [Test]
    public async Task FirstAndLastPageHaveOneLinkTest()
    {
        var first = await LoadAsync("intro", METADATA);
        var last = await LoadAsync("usage", METADATA);

        Assert.That(first!.PreviousPage, Is.Null);
        Assert.That(first.NextPage!.Slug, Is.EqualTo("setup"));
        Assert.That(last!.PreviousPage!.Slug, Is.EqualTo("setup"));
        Assert.That(last.NextPage, Is.Null);
    }

    [Test]
    public async Task UnknownPageIsNullTest()
    {
        Assert.That(await LoadAsync("missing", METADATA), Is.Null);
    }

    #endregion

    #region Tools

    private static Task<DocPage?> LoadAsync(string slug, string metadata)
    {
        var routes = new Dictionary<string, string>
        {
            ["content-metadata.json"] = metadata,
            ["content/index.json"] = """{"blog":[],"projects":[],"articles":[],"docs":["01-intro.md","02-setup.md","03-usage.md"],"features":[],"sections":{}}""",
            ["content/docs/01-intro.md"] = "---\ntitle: Intro\n---\n\nIntro.",
            ["content/docs/02-setup.md"] = "---\ntitle: Setup\n---\n\nSetup.",
            ["content/docs/03-usage.md"] = "---\ntitle: Usage\n---\n\nUsage."
        };
        var http = new HttpClient(new RouteHandler(routes)) { BaseAddress = new Uri("http://localhost/") };

        return DocPageViewModel.LoadDocAsync(slug,
            new ContentMetadataService(http),
            new ContentService(http, new MarkdownService(), new ContentParser()));
    }

    private sealed class RouteHandler(Dictionary<string, string> routes) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var found = routes.TryGetValue(request.RequestUri!.AbsolutePath.TrimStart('/'), out var content);

            return Task.FromResult(found
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(content!, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    #endregion
}
