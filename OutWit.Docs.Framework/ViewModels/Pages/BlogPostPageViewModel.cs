using Microsoft.AspNetCore.Components;
using OutWit.Common.MVVM.Blazor.ViewModels;
using OutWit.Docs.Framework.Content;
using OutWit.Docs.Framework.Models;
using OutWit.Docs.Framework.Services;

namespace OutWit.Docs.Framework.ViewModels.Pages;

public class BlogPostPageViewModel : ViewModelBase
{
    #region Fields

    private BlogPost? m_post;
    private bool m_loading = true;
    private string m_processedContent = string.Empty;
    private List<EmbeddedComponent> m_embeddedComponents = [];

    #endregion

    #region Initialization

    protected override async Task OnParametersSetAsync()
    {
        m_loading = true;
        m_post = await ContentService.GetBlogPostAsync(Slug);

        if (m_post != null)
        {
            m_processedContent = m_post.HtmlContent;
            m_embeddedComponents = m_post.EmbeddedComponents;
        }

        m_loading = false;
    }

    #endregion

    #region Properties

    protected BlogPost? Post => m_post;

    protected bool Loading => m_loading;

    protected string ProcessedContent => m_processedContent;

    protected List<EmbeddedComponent> EmbeddedComponents => m_embeddedComponents;

    #endregion

    #region Parameters

    [Parameter, EditorRequired]
    public string Slug { get; set; } = string.Empty;
    
    /// <summary>
    /// The name to end the page title with. The site's own name by default.
    /// </summary>
    [Parameter]
    public string? SiteName { get; set; }
    
    [Parameter]
    public string BackUrl { get; set; } = "/blog";
    
    [Parameter]
    public string BackLinkText { get; set; } = "\u2190 Back to Blog";

    #endregion

    #region Injected Dependencies

    [Inject]
    public ContentService ContentService { get; set; } = null!;

    #endregion
}
