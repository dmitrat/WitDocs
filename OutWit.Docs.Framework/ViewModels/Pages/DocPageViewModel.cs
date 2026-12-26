using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using OutWit.Common.MVVM.Blazor.ViewModels;
using OutWit.Docs.Framework.Content;
using OutWit.Docs.Framework.Models;
using OutWit.Docs.Framework.Services;

namespace OutWit.Docs.Framework.ViewModels.Pages;

public class DocPageViewModel : ViewModelBase
{
    #region Fields

    private Models.DocPage? m_doc;
    private bool m_loading = true;
    private string m_activeHeadingId = string.Empty;
    private string m_lastLoadedSlug = string.Empty;
    private string m_processedContent = string.Empty;
    private List<EmbeddedComponent> m_embeddedComponents = [];

    #endregion

    #region Initialization

    protected override async Task OnParametersSetAsync()
    {
        if (Slug != m_lastLoadedSlug)
        {
            await LoadDoc();
        }
    }

    #endregion

    #region Functions

    private async Task LoadDoc()
    {
        m_loading = true;
        m_lastLoadedSlug = Slug;
        StateHasChanged();

        try
        {
            m_doc = await LoadDocAsync(Slug, ContentMetadataService, ContentService);

            if (m_doc != null)
            {
                m_processedContent = m_doc.HtmlContent;
                m_embeddedComponents = m_doc.EmbeddedComponents;

                if (m_doc.TableOfContents.Count > 0)
                {
                    m_activeHeadingId = m_doc.TableOfContents[0].Id;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading doc: {ex.Message}");
            m_doc = null;
        }

        m_loading = false;
    }

    /// <summary>
    /// A documentation page with the links to its neighbours. A page opened by its address
    /// is loaded alone, so the neighbours come from the list of pages.
    /// </summary>
    /// <param name="slug">The page's slug.</param>
    /// <param name="metadataService">The pre-built metadata index.</param>
    /// <param name="contentService">The content files.</param>
    /// <returns>The page, or null when the site has no such page.</returns>
    internal static async Task<Models.DocPage?> LoadDocAsync(string slug, ContentMetadataService metadataService, ContentService contentService)
    {
        var doc = await contentService.GetDocAsync(slug);
        if (doc == null)
            return null;

        var docs = await DocsIndexPageViewModel.LoadDocsAsync(metadataService, contentService);
        var index = docs.FindIndex(item => item.Slug.Equals(doc.Slug, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
            return doc;

        doc.PreviousPage = GetNavLink(docs, index - 1);
        doc.NextPage = GetNavLink(docs, index + 1);

        return doc;
    }

    private static DocNavLink? GetNavLink(List<DocMetadata> docs, int index)
    {
        if (index < 0 || index >= docs.Count)
            return null;

        return new DocNavLink { Slug = docs[index].Slug, Title = docs[index].Title };
    }

    protected async Task ScrollToHeading(string headingId)
    {
        m_activeHeadingId = headingId;
        await JS.InvokeVoidAsync("scrollToElement", headingId);
    }

    #endregion

    #region Properties

    protected Models.DocPage? Doc => m_doc;

    protected bool Loading => m_loading;

    protected string ActiveHeadingId => m_activeHeadingId;

    protected string ProcessedContent => m_processedContent;

    protected List<EmbeddedComponent> EmbeddedComponents => m_embeddedComponents;

    #endregion

    #region Parameters

    [Parameter, EditorRequired]
    public string Slug { get; set; } = string.Empty;
    
    [Parameter]
    public bool ShowToc { get; set; } = true;
    
    [Parameter]
    public string TocTitle { get; set; } = "ON THIS PAGE";
    
    [Parameter]
    public string BackUrl { get; set; } = "/";
    
    [Parameter]
    public string BackLinkText { get; set; } = "\u2190 Back";

    #endregion

    #region Injected Dependencies

    [Inject]
    public ContentService ContentService { get; set; } = null!;

    [Inject]
    public ContentMetadataService ContentMetadataService { get; set; } = null!;
    
    [Inject]
    public IJSRuntime JS { get; set; } = null!;

    #endregion
}
