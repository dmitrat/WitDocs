using System.Net;
using System.Text;
using OutWit.Docs.Framework.Models;
using OutWit.Docs.Framework.Services;
using OutWit.Docs.Framework.ViewModels.Pages;

namespace OutWit.Docs.Framework.Tests.ViewModels;

/// <summary>
/// Tests for the list of documentation pages behind <see cref="DocsIndexPageViewModel"/>.
/// </summary>
[TestFixture]
public class DocsIndexPageViewModelTests
{
    #region Constants

    private const string METADATA = """
        {"blog":[],"projects":[],"articles":[],"features":[],"sections":{},
         "docs":[{"slug":"getting-started","title":"Getting Started","description":"First steps.","order":1},
                 {"slug":"reference","title":"Reference","description":"","order":2}]}
        """;

    private const string EMPTY_METADATA =
        """{"blog":[],"projects":[],"articles":[],"docs":[],"features":[],"sections":{}}""";

    private const string INDEX =
        """{"blog":[],"projects":[],"articles":[],"docs":["02-reference.md","01-getting-started.md"],"features":[],"sections":{}}""";

    #endregion

    #region Tests

    [Test]
    public async Task LoadDocsUsesThePrebuiltMetadataTest()
    {
        var docs = await LoadAsync(new() { ["content-metadata.json"] = METADATA });

        Assert.That(docs.Select(doc => doc.Slug), Is.EqualTo(new[] { "getting-started", "reference" }));
        Assert.That(docs[0].Title, Is.EqualTo("Getting Started"));
        Assert.That(docs[0].Description, Is.EqualTo("First steps."));
    }

    [Test]
    public async Task LoadDocsReadsTheFilesWithoutMetadataTest()
    {
        // The placeholder a Debug build leaves in place of the metadata lists nothing.
        var docs = await LoadAsync(new()
        {
            ["content-metadata.json"] = EMPTY_METADATA,
            ["content/index.json"] = INDEX,
            ["content/docs/01-getting-started.md"] = "---\ntitle: Getting Started\ndescription: First steps.\n---\n\nBody.",
            ["content/docs/02-reference.md"] = "---\ntitle: Reference\n---\n\nBody."
        });

        Assert.That(docs.Select(doc => doc.Slug), Is.EqualTo(new[] { "getting-started", "reference" }));
        Assert.That(docs[0].Title, Is.EqualTo("Getting Started"));
        Assert.That(docs[0].Description, Is.EqualTo("First steps."));
        Assert.That(docs[1].Description, Is.Empty);
    }

    [Test]
    public async Task LoadDocsIsEmptyForASiteWithoutDocsTest()
    {
        var docs = await LoadAsync(new() { ["content/index.json"] = EMPTY_METADATA });

        Assert.That(docs, Is.Empty);
    }

    #endregion

    #region Tools

    private static Task<List<DocMetadata>> LoadAsync(Dictionary<string, string> routes)
    {
        var http = new HttpClient(new RouteHandler(routes)) { BaseAddress = new Uri("http://localhost/") };

        return DocsIndexPageViewModel.LoadDocsAsync(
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
