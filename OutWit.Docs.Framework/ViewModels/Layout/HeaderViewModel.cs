using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using OutWit.Common.MVVM.Blazor.ViewModels;
using OutWit.Docs.Framework.Configuration;
using OutWit.Docs.Framework.Content;
using OutWit.Docs.Framework.Models;
using OutWit.Docs.Framework.Services;

namespace OutWit.Docs.Framework.ViewModels.Layout;

public class HeaderViewModel : ViewModelBase, IDisposable
{
    #region Fields

    private SiteConfig? m_config;
    private bool m_mobileMenuOpen;
    private string m_searchQuery = string.Empty;

    #endregion

    #region Initialization

    protected override async Task OnInitializedAsync()
    {
        m_config = await ConfigService.GetConfigAsync();
        
        await PopulateDynamicMenus();
        
        NavigationManager.LocationChanged += OnLocationChanged;
        ThemeService.ThemeChanged += OnThemeChanged;
    }

    private async Task PopulateDynamicMenus()
    {
        if (m_config?.Navigation == null)
            return;

        // Try to use pre-built navigation index first (fast path)
        var navIndex = await NavigationService.GetNavigationIndexAsync();
        var hasNavIndex = navIndex.Projects.Count > 0 
                          || navIndex.Articles.Count > 0 
                          || navIndex.Docs.Count > 0 
                          || navIndex.Sections.Count > 0;

        if (hasNavIndex)
        {
            // Fast path: use pre-built navigation index
            await PopulateDynamicMenusFromIndex(navIndex);
        }
        else
        {
            // Fallback: load from content (slow path for development)
            await PopulateDynamicMenusFromContent();
        }
    }

    /// <summary>
    /// Fast path: populate menus from pre-built navigation index.
    /// </summary>
    private async Task PopulateDynamicMenusFromIndex(NavigationIndex navIndex)
    {
        if (m_config?.Navigation == null)
            return;

        foreach (var navItem in m_config.Navigation)
        {
            PopulateMenuFromIndex(navItem, "/articles", "article", navIndex.Articles);
            PopulateMenuFromIndex(navItem, "/docs", "docs", navIndex.Docs);
            PopulateProjectsMenuFromIndex(navItem, navIndex.Projects);
            
            // Populate dynamic sections
            await PopulateSectionMenuFromIndex(navItem, navIndex);
        }
        
        AddHeaderProjectsFromIndex(navIndex.Projects);
    }

    private void PopulateMenuFromIndex(NavItem navItem, string href, string routePrefix, List<NavigationMenuItem> items)
    {
        if (navItem.Href != href || navItem.Children.Count != 0)
            return;

        navItem.Children = items
            .Where(i => i.ShowInMenu)
            .OrderBy(i => i.Order)
            .Select(i => new NavItem
            {
                Title = i.DisplayTitle,
                Href = $"/{routePrefix}/{i.Slug}"
            })
            .ToList();
    }

    private void PopulateProjectsMenuFromIndex(NavItem navItem, List<NavigationMenuItem> projects)
    {
        if ((navItem.Href != "/#projects" && navItem.Href != "/projects") || navItem.Children.Count != 0)
            return;

        navItem.Children = projects
            .Where(p => p.ShowInMenu)
            .OrderBy(p => p.Order)
            .Select(p => new NavItem
            {
                Title = p.DisplayTitle,
                Href = $"/project/{p.Slug}"
            })
            .ToList();
    }

    private Task PopulateSectionMenuFromIndex(NavItem navItem, NavigationIndex navIndex)
    {
        // Skip if already has children or doesn't start with /
        if (navItem.Children.Count != 0 || !navItem.Href.StartsWith("/"))
            return Task.CompletedTask;

        // Get section name from href (e.g., "/use-cases" -> "use-cases")
        var sectionName = navItem.Href.TrimStart('/').Split('/')[0];

        // Skip hardcoded sections
        if (sectionName is "articles" or "docs" or "projects" or "blog" or "" or "contact" or "search")
            return Task.CompletedTask;

        if (!navIndex.Sections.TryGetValue(sectionName, out var sectionItems) || sectionItems.Count == 0)
            return Task.CompletedTask;

        navItem.Children = sectionItems
            .Where(i => i.ShowInMenu)
            .OrderBy(i => i.Order)
            .Select(i => new NavItem
            {
                Title = i.DisplayTitle,
                Href = $"/{sectionName}/{i.Slug}"
            })
            .ToList();

        return Task.CompletedTask;
    }

    private void AddHeaderProjectsFromIndex(List<NavigationMenuItem> projects)
    {
        if (m_config?.Navigation == null)
            return;

        var headerProjects = projects
            .Where(p => p.ShowInHeader)
            .OrderBy(p => p.Order)
            .Select(p => new NavItem
            {
                Title = p.DisplayTitle,
                Href = $"/project/{p.Slug}"
            })
            .ToList();

        var contactIndex = m_config.Navigation.FindIndex(n =>
            n.Href.Equals("/contact", StringComparison.OrdinalIgnoreCase));
        var insertIndex = contactIndex >= 0 ? contactIndex : m_config.Navigation.Count;

        foreach (var headerProject in headerProjects)
        {
            if (!m_config.Navigation.Any(n => n.Href == headerProject.Href))
            {
                m_config.Navigation.Insert(insertIndex, headerProject);
                insertIndex++;
            }
        }
    }

    /// <summary>
    /// Fallback: populate menus from content (slow path for development).
    /// </summary>
    private async Task PopulateDynamicMenusFromContent()
    {
        if (m_config?.Navigation == null)
            return;
            
        var articles = await ContentService.GetArticlesAsync();
        var projects = await ContentService.GetProjectsAsync();
        var docs = await ContentService.GetDocsAsync();
        
        foreach (var navItem in m_config.Navigation)
        {
            PopulateArticlesDropdown(navItem, articles);
            PopulateDocsDropdown(navItem, docs);
            PopulateProjectsDropdown(navItem, projects);
            
            // Populate dynamic sections from ContentSections config
            await PopulateSectionDropdown(navItem);
        }
        
        AddHeaderProjects(projects);
    }

    private async Task PopulateSectionDropdown(NavItem navItem)
    {
        // Skip if already has children or doesn't start with /
        if (navItem.Children.Count != 0 || !navItem.Href.StartsWith("/"))
            return;
            
        // Get section name from href (e.g., "/use-cases" -> "use-cases")
        var sectionName = navItem.Href.TrimStart('/').Split('/')[0];
        
        // Skip hardcoded sections
        if (sectionName is "articles" or "docs" or "projects" or "blog" or "" or "contact" or "search")
            return;
            
        var sectionArticles = await ContentService.GetSectionArticlesAsync(sectionName);
        if (sectionArticles.Count == 0)
            return;
            
        navItem.Children = sectionArticles
            .Where(a => a.ShowInMenu)
            .OrderBy(a => a.Order)
            .Select(a => new NavItem
            {
                Title = !string.IsNullOrEmpty(a.MenuTitle) ? a.MenuTitle : a.Title,
                Href = $"/{sectionName}/{a.Slug}"
            })
            .ToList();
    }

    private void PopulateArticlesDropdown(NavItem navItem, List<ArticleCard> articles)
    {
        if (navItem.Href != "/articles" || navItem.Children.Count != 0)
            return;
            
        navItem.Children = articles
            .Where(a => a.ShowInMenu)
            .OrderBy(a => a.Order)
            .Select(a => new NavItem
            {
                Title = !string.IsNullOrEmpty(a.MenuTitle) ? a.MenuTitle : a.Title,
                Href = $"/article/{a.Slug}"
            })
            .ToList();
    }

    private void PopulateDocsDropdown(NavItem navItem, List<DocPage> docs)
    {
        if (navItem.Href != "/docs" || navItem.Children.Count != 0)
            return;
            
        navItem.Children = docs
            .OrderBy(d => d.Order)
            .Select(d => new NavItem
            {
                Title = d.Title,
                Href = $"/docs/{d.Slug}"
            })
            .ToList();
    }

    private void PopulateProjectsDropdown(NavItem navItem, List<ProjectCard> projects)
    {
        if ((navItem.Href != "/#projects" && navItem.Href != "/projects") || navItem.Children.Count != 0)
            return;
            
        navItem.Children = projects
            .Where(p => p.ShowInMenu)
            .OrderBy(p => p.Order)
            .Select(p => new NavItem
            {
                Title = !string.IsNullOrEmpty(p.MenuTitle) ? p.MenuTitle : p.Title,
                Href = $"/project/{p.Slug}"
            })
            .ToList();
    }

    private void AddHeaderProjects(List<ProjectCard> projects)
    {
        if (m_config?.Navigation == null)
            return;
            
        var headerProjects = projects
            .Where(p => p.ShowInHeader)
            .OrderBy(p => p.Order)
            .Select(p => new NavItem
            {
                Title = !string.IsNullOrEmpty(p.MenuTitle) ? p.MenuTitle : p.Title,
                Href = $"/project/{p.Slug}"
            })
            .ToList();
        
        var contactIndex = m_config.Navigation.FindIndex(n => 
            n.Href.Equals("/contact", StringComparison.OrdinalIgnoreCase));
        var insertIndex = contactIndex >= 0 ? contactIndex : m_config.Navigation.Count;
        
        foreach (var headerProject in headerProjects)
        {
            if (!m_config.Navigation.Any(n => n.Href == headerProject.Href))
            {
                m_config.Navigation.Insert(insertIndex, headerProject);
                insertIndex++;
            }
        }
    }

    #endregion

    #region Functions

    protected string GetCurrentPath()
    {
        return "/" + NavigationManager.ToBaseRelativePath(NavigationManager.Uri);
    }

    #endregion

    #region Responsive

    /// <summary>
    /// The header's responsive ladder as a stylesheet. A media query cannot read
    /// a custom property, so a per-site breakpoint has to be written into rules
    /// rather than passed to the stylesheet as a variable.
    /// </summary>
    protected MarkupString ResponsiveStyle =>
        new(BuildResponsiveCss(ResolveCollapseBreakpoint(m_config)));

    /// <summary>
    /// The configured collapse width, clamped to what makes sense.
    /// </summary>
    internal static int ResolveCollapseBreakpoint(SiteConfig? config)
    {
        var value = config?.Header?.CollapseBreakpoint ?? HeaderConfig.DEFAULT_COLLAPSE_BREAKPOINT;

        return Math.Clamp(value,
            HeaderConfig.MIN_COLLAPSE_BREAKPOINT,
            HeaderConfig.MAX_COLLAPSE_BREAKPOINT);
    }

    /// <summary>
    /// Build the three steps the header gives way in, from the one width the
    /// site configures: tighten, drop the search, hand over to the mobile menu.
    /// </summary>
    internal static string BuildResponsiveCss(int collapse)
    {
        var tighten = collapse + 300;
        var dropSearch = collapse + 150;

        return
            "<style>" +
            $"@media (max-width:{tighten}px){{" +
                ".header__container{gap:1rem}" +
                ".header__nav-link{padding:0.5rem 0.5rem;font-size:0.9rem}" +
                ".header__search{padding:0.4rem 0.75rem}" +
                ".header__search input{width:90px}" +
            "}" +
            $"@media (max-width:{dropSearch}px){{" +
                ".header__search{display:none}" +
                ".header__nav-link{padding:0.5rem 0.4rem}" +
            "}" +
            $"@media (max-width:{collapse}px){{" +
                ".header__nav{display:none}" +
                ".header__mobile-toggle{display:block}" +
                ".header__mobile-menu{display:block}" +
                "html:has(.header__mobile-menu),html:has(.header__mobile-menu) body{overflow:hidden}" +
                "html:has(.header__mobile-menu){scrollbar-gutter:stable}" +
            "}" +
            "</style>";
    }

    protected bool IsActive(string href)
    {
        return IsMatch(GetCurrentPath(), href);
    }

    /// <summary>
    /// Whether a dropdown entry is the one the current page belongs to.
    /// A landing section serves its lead article at the bare section route, so an
    /// "Overview" entry pointing at <c>/witsql</c> matches every page under it by
    /// prefix. Only the most specific matching sibling is active.
    /// </summary>
    protected bool IsActiveChild(NavItem parent, NavItem child)
    {
        return IsMostSpecificMatch(GetCurrentPath(), parent.Children, child);
    }

    /// <summary>
    /// Whether <paramref name="child"/> is the closest of its siblings to the current
    /// path. A sibling with a longer matching href describes the page better.
    /// </summary>
    internal static bool IsMostSpecificMatch(string currentPath, IReadOnlyList<NavItem>? siblings, NavItem child)
    {
        if (!IsMatch(currentPath, child.Href))
            return false;

        return siblings == null || !siblings.Any(sibling =>
            !ReferenceEquals(sibling, child) &&
            sibling.Href.Length > child.Href.Length &&
            IsMatch(currentPath, sibling.Href));
    }

    protected bool IsActiveDropdown(NavItem navItem)
    {
        if (navItem.Children?.Count > 0)
            return navItem.Children.Any(child => IsMatch(GetCurrentPath(), child.Href));
        return IsActive(navItem.Href);
    }

    /// <summary>
    /// Path matching for navigation highlighting. A link is active on its own page
    /// and on anything below it, comparing whole segments so that <c>/blog</c> does
    /// not light up on <c>/blogroll</c>. The root is active only on the root.
    /// </summary>
    internal static bool IsMatch(string currentPath, string href)
    {
        if (string.IsNullOrEmpty(href))
            return false;

        var path = NormalizePath(currentPath);
        var target = NormalizePath(href);

        if (target.Length == 0)
            return path.Length == 0;

        return path.Equals(target, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(target + "/", StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizePath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return "";

        var value = path.Split('?')[0].Split('#')[0];
        if (!value.StartsWith('/'))
            value = "/" + value;

        return value.TrimEnd('/');
    }

    protected void ToggleMobileMenu()
    {
        m_mobileMenuOpen = !m_mobileMenuOpen;
    }

    protected void CloseMobileMenu()
    {
        m_mobileMenuOpen = false;
    }
    
    protected void HandleSearch(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && !string.IsNullOrWhiteSpace(m_searchQuery))
        {
            NavigationManager.NavigateTo($"/search?q={Uri.EscapeDataString(m_searchQuery)}");
        }
    }
    
    protected void TriggerSearch()
    {
        if (!string.IsNullOrWhiteSpace(m_searchQuery))
        {
            NavigationManager.NavigateTo($"/search?q={Uri.EscapeDataString(m_searchQuery)}");
        }
    }
    
    protected async Task ToggleTheme()
    {
        await ThemeService.ToggleThemeAsync();
    }

    #endregion

    #region Event Handlers
    
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        InvokeAsync(StateHasChanged);
    }

    private void OnThemeChanged(ThemeMode theme)
    {
        StateHasChanged();
    }

    #endregion

    #region IDisposable

    protected override void Dispose(bool disposing)
    {
        NavigationManager.LocationChanged -= OnLocationChanged;
        ThemeService.ThemeChanged -= OnThemeChanged;
        base.Dispose(disposing);
    }

    #endregion

    #region Properties

    protected SiteConfig? Config => m_config;
    
    protected bool MobileMenuOpen
    {
        get => m_mobileMenuOpen;
        set => m_mobileMenuOpen = value;
    }
    
    protected string SearchQuery
    {
        get => m_searchQuery;
        set => m_searchQuery = value;
    }

    #endregion

    #region Injected Dependencies

    [Inject]
    public ConfigService ConfigService { get; set; } = null!;
    
    [Inject]
    public ContentService ContentService { get; set; } = null!;
    
    [Inject]
    public NavigationService NavigationService { get; set; } = null!;
    
    [Inject]
    public ThemeService ThemeService { get; set; } = null!;
    
    [Inject]
    public NavigationManager NavigationManager { get; set; } = null!;

    #endregion
}
