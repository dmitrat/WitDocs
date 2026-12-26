using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using OutWit.Docs.Framework.Components.Content;
using OutWit.Docs.Framework.Components.Pages;
using OutWit.Docs.Framework.ViewModels.Content;

namespace OutWit.Docs.Framework.Tests.ViewModels;

/// <summary>
/// Tests for what a page puts into the document's head: its title and canonical link.
/// </summary>
[TestFixture]
public class SeoHeadViewModelTests
{
    #region Constants

    private const string CONFIG = """{"siteName":"My Site","baseUrl":"https://example.com"}""";

    private const string INDEX =
        """{"blog":["2024-01-15-first.md","2024-02-15-second.md"],"projects":[],"articles":[],"docs":[],"features":[],"sections":{}}""";

    private const string FIRST = "---\ntitle: First post\npublishDate: 2024-01-15\nauthor: Ann\n---\n\nBody.";

    private const string SECOND =
        "---\ntitle: Second post\npublishDate: 2024-02-15\ncanonicalUrl: https://other.com/second/\n---\n\nBody.";

    #endregion

    #region Title Tests

    [TestCase("Getting Started", "My Site", "Getting Started - My Site")]
    [TestCase("", "My Site", "My Site")]
    [TestCase("My Site", "My Site", "My Site")]
    [TestCase("Getting Started", "", "Getting Started")]
    [TestCase("Blog - My Site", "My Site", "Blog - My Site")]
    [TestCase("Blog — OmnibusCloud", "OmnibusCloud", "Blog — OmnibusCloud")]
    [TestCase("OmnibusCloud — Millions of idle machines", "OmnibusCloud", "OmnibusCloud — Millions of idle machines")]
    [TestCase("OUTWIT | Embrace Efficiency", "OutWit", "OUTWIT | Embrace Efficiency")]
    [TestCase("Introducing WitRPC", "WitRPC", "Introducing WitRPC - WitRPC")]
    [TestCase("WitDatabase in the Browser", "WitDatabase", "WitDatabase in the Browser - WitDatabase")]
    [TestCase("WitDocs vs Astro", "WitDocs", "WitDocs vs Astro - WitDocs")]
    public void BuildFullTitleEndsWithTheSiteNameOnceTest(string title, string siteName, string expected)
    {
        Assert.That(SeoHeadViewModel.BuildFullTitle(title, siteName), Is.EqualTo(expected));
    }

    #endregion

    #region Head Tests

    [Test]
    public async Task HeadHasOneTitleWithTheSiteNameTest()
    {
        // A title inside HeadContent comes after the one the page was served with, and the
        // browser shows the first: the tab kept the title of the first page opened.
        var head = await RenderHeadAsync("/blog/first", builder => AddPost(builder, "first"));

        Assert.That(Titles(head), Is.EqualTo(new[] { "First post - My Site" }));
        Assert.That(head, Does.Contain("""<meta property="og:title" content="First post - My Site" />"""));
    }

    [Test]
    public async Task HeadTakesTheSiteNameGivenToThePostPageTest()
    {
        var head = await RenderHeadAsync("/blog/first", builder =>
        {
            builder.OpenComponent<BlogPostPage>(0);
            builder.AddComponentParameter(1, nameof(BlogPostPage.Slug), "first");
            builder.AddComponentParameter(2, nameof(BlogPostPage.SiteName), "Other Name");
            builder.CloseComponent();
        });

        Assert.That(Titles(head), Is.EqualTo(new[] { "First post - Other Name" }));
    }

    [Test]
    public async Task HeadOfTheHomePageHasTheSiteNameTest()
    {
        var head = await RenderHeadAsync("/", builder =>
        {
            builder.OpenComponent<HomePage>(0);
            builder.CloseComponent();
        });

        Assert.That(Titles(head), Is.EqualTo(new[] { "My Site" }));
    }

    [Test]
    public async Task HeadKeepsTheCurrentTitleWhileThePageLoadsTest()
    {
        var head = await RenderHeadAsync("/blog/first", builder =>
        {
            builder.OpenComponent<SeoHead>(0);
            builder.AddComponentParameter(1, nameof(SeoHead.Title), null);
            builder.CloseComponent();
        });

        Assert.That(Titles(head), Is.Empty);
    }

    [Test]
    public async Task HeadHasTheCanonicalOfALoadedPageTest()
    {
        // The canonical was settled before the post arrived, so a post published first on
        // another site named itself as the original.
        var head = await RenderHeadAsync("/blog/second", builder => AddPost(builder, "second"));

        Assert.That(Canonicals(head), Is.EqualTo(new[] { "https://other.com/second/" }));
    }

    [Test]
    public async Task HeadFollowsFromOnePostToAnotherTest()
    {
        await using var services = CreateServices("/blog/second");
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);

        var (before, after) = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync<PostSwitcher>();
            await root.QuiescenceTask;
            var first = root.ToHtmlString();

            services.GetRequiredService<NavigationManager>().NavigateTo("/blog/first");
            await PostSwitcher.Current!.ShowAsync("first");

            return (first, root.ToHtmlString());
        });

        Assert.That(Titles(before), Is.EqualTo(new[] { "Second post - My Site" }));
        Assert.That(Titles(after), Is.EqualTo(new[] { "First post - My Site" }));
        Assert.That(Canonicals(after), Is.EqualTo(new[] { "https://example.com/blog/first/" }));
    }

    [Test]
    public async Task HeadOfAPostDescribesItAsAnArticleTest()
    {
        var head = await RenderHeadAsync("/blog/first", builder => AddPost(builder, "first"));

        Assert.That(head, Does.Contain("""<meta property="og:type" content="article" />"""));
        Assert.That(head, Does.Contain("""<meta property="article:published_time" content="2024-01-15T00:00:00Z" />"""));
        Assert.That(head, Does.Contain("\"datePublished\": \"2024-01-15\"").And.Contain("\"name\": \"Ann\""));
    }

    [Test]
    public void JsonLdHasTheDateOfTheArticleTest()
    {
        using var json = JsonDocument.Parse(SeoHeadViewModel.BuildJsonLd(
            "A \"quoted\" title", "Text.", null, "My Site", new DateTime(2026, 2, 6), "https://example.com/article/a/"));

        Assert.That(json.RootElement.GetProperty("headline").GetString(), Is.EqualTo("A \"quoted\" title"));
        Assert.That(json.RootElement.GetProperty("datePublished").GetString(), Is.EqualTo("2026-02-06"));
        Assert.That(json.RootElement.GetProperty("author").GetProperty("name").GetString(), Is.EqualTo("My Site"));
    }

    [Test]
    public void JsonLdOfAPageWithoutADateHasNoDateTest()
    {
        // It used to say today, a new publication date on every visit.
        using var json = JsonDocument.Parse(SeoHeadViewModel.BuildJsonLd("Title", "Text.", null, "My Site", null, null));

        Assert.That(json.RootElement.TryGetProperty("datePublished", out _), Is.False);
    }

    #endregion

    #region Tools

    private static void AddPost(RenderTreeBuilder builder, string slug)
    {
        builder.OpenComponent<BlogPostPage>(0);
        builder.AddComponentParameter(1, nameof(BlogPostPage.Slug), slug);
        builder.CloseComponent();
    }

    private static string[] Titles(string html)
    {
        return Regex.Matches(html, "<title>(.*?)</title>").Select(match => match.Groups[1].Value).ToArray();
    }

    private static string[] Canonicals(string html)
    {
        return Regex.Matches(html, "<link rel=\"canonical\" href=\"(.*?)\"").Select(match => match.Groups[1].Value).ToArray();
    }

    private static async Task<string> RenderHeadAsync(string path, RenderFragment page)
    {
        await using var services = CreateServices(path);
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync<HeadHost>(ParameterView.FromDictionary(
                new Dictionary<string, object?> { [nameof(HeadHost.ChildContent)] = page }));

            return root.ToHtmlString();
        });
    }

    private static ServiceProvider CreateServices(string path)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOutWitWebFramework();
        services.AddScoped(_ => new HttpClient(new SiteHandler()) { BaseAddress = new Uri("http://localhost/") });
        services.AddSingleton<NavigationManager>(new TestNavigationManager(path));
        services.AddSingleton<IJSRuntime, NoJsRuntime>();

        return services.BuildServiceProvider();
    }

    #endregion

    #region Site

    /// <summary>
    /// The head and a page in one tree: the page's head content is rendered by HeadOutlet.
    /// </summary>
    private sealed class HeadHost : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<HeadOutlet>(0);
            builder.CloseComponent();
            builder.AddContent(1, ChildContent);
        }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }
    }

    /// <summary>
    /// One post page whose slug changes, as the router does between two pages of a route.
    /// </summary>
    private sealed class PostSwitcher : ComponentBase
    {
        private string m_slug = "second";

        protected override void OnInitialized() => Current = this;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<HeadOutlet>(0);
            builder.CloseComponent();
            builder.OpenRegion(1);
            AddPost(builder, m_slug);
            builder.CloseRegion();
        }

        public async Task ShowAsync(string slug)
        {
            m_slug = slug;
            StateHasChanged();

            // The post loads in the background; give it a few turns of the dispatcher.
            for (var turn = 0; turn < 50; turn++)
                await Task.Delay(5);
        }

        public static PostSwitcher? Current { get; private set; }
    }

    private sealed class SiteHandler : HttpMessageHandler
    {
        private static readonly Dictionary<string, string> ROUTES = new()
        {
            ["site.config.json"] = CONFIG,
            ["content/index.json"] = INDEX,
            ["content/blog/2024-01-15-first.md"] = FIRST,
            ["content/blog/2024-02-15-second.md"] = SECOND
        };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // Never at once, as over the network: a page is rendered before its content arrives.
            await Task.Delay(1, cancellationToken);

            return ROUTES.TryGetValue(request.RequestUri!.AbsolutePath.TrimStart('/'), out var content)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(content, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager(string path)
        {
            Initialize("http://localhost/", $"http://localhost{path}");
        }

        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
            Uri = ToAbsoluteUri(uri).ToString();
        }
    }

    private sealed class NoJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }

    #endregion
}
