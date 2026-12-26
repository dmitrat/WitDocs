using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using OutWit.Docs.Framework.Components.Pages;

namespace OutWit.Docs.Framework.Tests;

/// <summary>
/// Checks the pages of the <c>dotnet new witdocs</c> template against the framework.
/// Razor takes an unknown component for a plain HTML element and only warns, so a new
/// site builds and shows an empty page: its /docs pages did so for every release that
/// named a component the framework does not have.
/// </summary>
[TestFixture]
public class TemplatePagesTests
{
    #region Tests

    [TestCaseSource(nameof(TemplatePages))]
    public void TemplatePageUsesComponentsOfTheFrameworkTest(string page)
    {
        var markup = File.ReadAllText(Path.Combine(TemplatePagesRoot(), page));
        var names = Regex.Matches(markup, @"<(?<name>[A-Z]\w*)")
            .Select(match => match.Groups["name"].Value)
            .Distinct()
            .ToList();

        Assert.That(names, Is.Not.Empty);

        foreach (var name in names)
        {
            var component = typeof(HomePage).Assembly.GetType($"{typeof(HomePage).Namespace}.{name}");

            Assert.That(component, Is.Not.Null, $"{page} uses <{name}>, which the framework does not have.");
            Assert.That(typeof(IComponent).IsAssignableFrom(component), Is.True, $"<{name}> is not a component.");
        }
    }

    [Test]
    public void SearchPageReadsTheQueryOfTheHeaderSearchTest()
    {
        // HeaderViewModel opens /search?q=..., and a query parameter binds by name.
        var markup = File.ReadAllText(Path.Combine(TemplatePagesRoot(), "Search.razor"));

        Assert.That(markup, Does.Contain("[SupplyParameterFromQuery(Name = \"q\")]"));
    }

    #endregion

    #region Tools

    private static IEnumerable<string> TemplatePages()
    {
        return Directory.EnumerateFiles(TemplatePagesRoot(), "*.razor").Select(path => Path.GetFileName(path));
    }

    /// <summary>
    /// The template's Pages directory, found by walking up from the test binary.
    /// </summary>
    private static string TemplatePagesRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "OutWit.Docs.Templates", "templates", "witdocs", "Pages");
            if (Directory.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("The template's Pages directory was not found above the test binary.");
    }

    #endregion
}
