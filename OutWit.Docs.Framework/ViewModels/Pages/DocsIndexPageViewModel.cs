using Microsoft.AspNetCore.Components;
using OutWit.Common.MVVM.Blazor.ViewModels;
using OutWit.Docs.Framework.Models;
using OutWit.Docs.Framework.Services;

namespace OutWit.Docs.Framework.ViewModels.Pages;

/// <summary>
/// The list of a site's documentation pages, in their menu order.
/// </summary>
public class DocsIndexPageViewModel : ViewModelBase
{
    #region Fields

    private List<DocMetadata> m_docs = [];
    private bool m_loading = true;

    #endregion

    #region Initialization

    protected override async Task OnInitializedAsync()
    {
        try
        {
            m_docs = await LoadDocsAsync(ContentMetadataService, ContentService);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading docs: {ex.Message}");
            m_docs = [];
        }
        m_loading = false;
    }

    #endregion

    #region Functions

    /// <summary>
    /// The documentation pages from the pre-built metadata, or from the markdown files
    /// themselves when the site has no metadata (development).
    /// </summary>
    /// <param name="metadataService">The pre-built metadata index.</param>
    /// <param name="contentService">The content files, read when there is no index.</param>
    /// <returns>The pages, sorted by their order.</returns>
    internal static async Task<List<DocMetadata>> LoadDocsAsync(ContentMetadataService metadataService, ContentService contentService)
    {
        if (await metadataService.IsMetadataIndexAvailableAsync())
            return await metadataService.GetDocsMetadataAsync();

        var docs = await contentService.GetDocsAsync();

        return docs.Select(doc => new DocMetadata
        {
            Slug = doc.Slug,
            Title = doc.Title,
            Description = doc.Description,
            Order = doc.Order,
            ParentSlug = doc.ParentSlug ?? string.Empty
        }).ToList();
    }

    protected string GetDocUrl(string slug) => $"{DocUrlPrefix}/{slug}";

    #endregion

    #region Properties

    protected List<DocMetadata> Docs => m_docs;

    protected bool Loading => m_loading;

    #endregion

    #region Parameters

    [Parameter]
    public string Title { get; set; } = "Documentation";

    [Parameter]
    public string? Description { get; set; }

    [Parameter]
    public string SeoTitle { get; set; } = "Documentation";

    [Parameter]
    public string SeoDescription { get; set; } = string.Empty;

    [Parameter]
    public string DocUrlPrefix { get; set; } = "/docs";

    #endregion

    #region Injected Dependencies

    [Inject]
    public ContentService ContentService { get; set; } = null!;

    [Inject]
    public ContentMetadataService ContentMetadataService { get; set; } = null!;

    #endregion
}
