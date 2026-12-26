# OutWit.Docs.Framework

Part of [WitDocs](https://witdocs.io) — a Blazor WebAssembly framework for building content-driven static websites with markdown-based content management, SEO optimization, and automatic content generation. All in C#: a .NET developer can build and extend a docs/content site without writing any JavaScript.

## Features

- Reusable Page Components - HomePage, BlogListPage, ProjectPage, ArticlePage, DocPage, etc.
- Markdown Content - Write content in markdown with YAML frontmatter
- **Syntax highlighting + copy button** - Fenced code is highlighted at build/render time in C# (ColorCode), themed for light/dark — no client-side highlighter
- **Pluggable components** - Embed your own Blazor components in markdown via `[[Name ...]]` with `AddContentComponent<T>("Name")` — no framework changes
- SEO Optimized - SeoHead with Open Graph, Twitter Cards, JSON-LD; trailing-slash canonical consistency
- Static Site Generation (SSG) - Pre-rendered, crawler-visible HTML that's readable without JavaScript
- Open Graph Images - Auto-generated social media preview images
- RSS Feed - Automatic RSS feed generation for blog posts
- Pre-built Search Index - Client-side full-text search with pre-generated index
- **Fast Navigation & List Pages** - Pre-built navigation/metadata indices for instant rendering
- Theme Support - Light/dark mode with CSS variables from theme.css
- Responsive Design - Mobile-first CSS framework
- Multiple Hosting Providers - Cloudflare Pages, Netlify, Vercel, GitHub Pages

## Installation

### From NuGet

```bash
dotnet add package OutWit.Docs.Framework
```

### From Source

```xml
<ProjectReference Include="path/to/OutWit.Docs.Framework.csproj" />
```

## Quick Start

### 1. Project Structure

```
your-site/
    Pages/               # Thin page wrappers
    wwwroot/
        content/         # Markdown content
            blog/
            projects/
            articles/
            docs/
        css/
            theme.css    # Your color scheme
            site.css     # Site-specific styles
        images/
        site.config.json
    Program.cs
    YourSite.csproj
```

### 2. Configure Your Site

Create `wwwroot/site.config.json`:

```json
{
  "siteName": "My Site",
  "baseUrl": "https://example.com",
  "logoLight": "/images/logo-light.svg",
  "logoDark": "/images/logo-dark.svg",
  "defaultTheme": "dark",
  "navigation": [
    { "title": "Home", "href": "/" },
    { "title": "Blog", "href": "/blog" },
    { "title": "Contact", "href": "/contact" }
  ],
  "footer": {
    "copyright": "Your Name",
    "socialLinks": [
      { "platform": "github", "url": "https://github.com/you" }
    ]
  },
  "seo": {
    "defaultImage": "/images/social-card.png",
    "twitterHandle": "@yourhandle"
  }
}
```

All settings: [site.config.json](https://witdocs.io/docs/site-config/).

### 3. Create Theme Colors

Create `wwwroot/css/theme.css`:

```css
:root {
    --color-background: #ffffff;
    --color-text-primary: #333333;
    --color-accent: #007CF0;
    /* ... other variables */
}

[data-theme="dark"] {
    --color-background: #1f1f1f;
    --color-text-primary: #d1d1d1;
    --color-accent: #00a3ff;
}
```

### 4. Create Pages

```razor
@* Pages/Index.razor *@
@page "/"
@using OutWit.Docs.Framework.Components.Pages

<HomePage />
```

```razor
@* Pages/Blog.razor *@
@page "/blog"
@using OutWit.Docs.Framework.Components.Pages

<BlogListPage />
```

```razor
@* Pages/BlogPost.razor *@
@page "/blog/{Slug}"
@using OutWit.Docs.Framework.Components.Pages

<BlogPostPage Slug="@Slug" />

@code {
    [Parameter] public string Slug { get; set; } = "";
}
```

## Content Structure

### Markdown with Frontmatter

```yaml
---
title: 'My Blog Post'
description: 'Short description for SEO'
summary: |
  Longer summary with **markdown** support
tags: [blazor, dotnet, web]
publishDate: 2024-01-15
menuTitle: 'Short Title'    # Optional: short title for navigation menus
showInMenu: true            # Show in dropdown menus (default: true)
showInHeader: false         # Show as top-level nav item (projects only)
---

# Content starts here

Your markdown content...
```

### Content Folders

```
wwwroot/content/
    index.json           # Auto-generated manifest
    blog/
        2024-01-15-post-title.md
    projects/
        01-project-name/
            index.md
            image.png
    articles/
        my-article.md
    docs/
        getting-started.md
```

## Page Components

| Component | Route | Description |
|-----------|-------|-------------|
| HomePage | / | Home page with hero and projects |
| BlogListPage | /blog | Blog listing with search |
| BlogPostPage | /blog/{slug} | Individual blog post |
| ProjectPage | /project/{slug} | Project detail page |
| ArticlePage | /article/{slug} | Article with TOC |
| DocsIndexPage | /docs | List of documentation pages |
| DocPage | /docs/{slug} | Documentation page |
| SearchPage | /search | Search results |
| ContactPage | /contact | Contact form |
| NotFoundPage | * | 404 page |

## Custom Markdown Components

You can embed components directly in markdown content using `[[Name ...]]` syntax.
The framework ships built-in components (`YouTube`, `Svg`, `FloatingImage`), and
you can register your own **without modifying the framework**.

1. Create a Blazor component that takes its values as `[Parameter]`s (parameters
   are supplied as strings from the markdown attributes; block components also
   receive `InnerContent` and `BasePath`):

```razor
@* PricingTable.razor *@
<div class="pricing pricing--@Plan">...</div>

@code {
    [Parameter] public string Plan { get; set; } = "free";
}
```

2. Register it in `Program.cs` after `AddOutWitWebFramework()`:

```csharp
builder.Services.AddOutWitWebFramework();
builder.Services.AddContentComponent<PricingTable>("Pricing");
```

3. Use it in any markdown file:

```markdown
Here are our plans:

[[Pricing plan="pro"]]
```

Block (wrapper) syntax with inner content is also supported:

```markdown
[[Note type="warning"]]
This is important.
[[/Note]]
```

**Static site generation:** embedded components can't be rendered to static HTML
at build time, so the generator degrades them gracefully for crawlers — block
components keep their inner content (still indexed), self-closing components are
omitted. The live Blazor app renders the real component after hydration.

## Build Configuration

### MSBuild Properties

```xml
<PropertyGroup>
  <!-- Force content generation (default: Release only) -->
  <OutWitGenerateContent>true</OutWitGenerateContent>
  
  <!-- Enable generation in Debug mode (default: false) -->
  <OutWitGenerateInDebug>true</OutWitGenerateInDebug>
  
  <!-- Turn specific generators on or off -->
  <OutWitGenerateStaticPages>true</OutWitGenerateStaticPages>
  <OutWitGenerateSearchIndex>true</OutWitGenerateSearchIndex>
  <OutWitGenerateRssFeed>true</OutWitGenerateRssFeed>
  <OutWitGenerateOgImages>false</OutWitGenerateOgImages>
  
  <!-- Hosting provider: cloudflare, netlify, vercel, github, none -->
  <OutWitHostingProvider>cloudflare</OutWitHostingProvider>
</PropertyGroup>
```

### Development Mode

For faster development experience, enable content generation in Debug mode:

```xml
<PropertyGroup>
  <OutWitGenerateInDebug>true</OutWitGenerateInDebug>
</PropertyGroup>
```

This generates navigation and metadata indices during Debug builds, providing:
- Instant menu rendering (no markdown parsing)
- Fast list pages (BlogListPage, DocsIndexPage, HomePage)
- Static HTML pages are NOT generated in Debug mode by default

Sites created from the template have this on. Without it, a Debug build generates nothing: the
site shows the files that `content/index.json` lists, and a file added since the last generator
run does not appear.

### Automatic Generation

At the start of a Release build, the framework automatically runs the [OutWit.Docs.Generator](../OutWit.Docs.Generator/) tool to generate:

- `content/index.json` - Content manifest
- `navigation-index.json` - Pre-built navigation menu data (v1.2.0+)
- `content-metadata.json` - Pre-built content metadata for lists (NEW in v1.3.0)
- `sitemap.xml` - SEO sitemap
- `robots.txt` - Crawler rules
- `search-index.json` - Pre-built search index
- `feed.xml` - RSS feed for blog
- `*/index.html` - Static HTML pages for SEO
- Hosting provider config (`_headers` and `_routes.json` for Cloudflare Pages)

A site created from the template pins the Generator in `.config/dotnet-tools.json`, and the
build restores it by itself. A project without a tool manifest needs it installed once:

```bash
dotnet tool install -g OutWit.Docs.Generator
```

Then publish in Release mode:

```bash
dotnet publish -c Release -o publish
```

### Manual Generation

```bash
# --site points at the project dir; --output defaults to <site>/wwwroot
witdocs-generate --site ./MySite --url https://example.com --hosting cloudflare
```

For OG images (requires Playwright):

```bash
npx playwright@1.57.0 install chromium
witdocs-generate --site ./MySite --og-images
```

See [OutWit.Docs.Generator](../OutWit.Docs.Generator/) for the full CLI option list.

## Performance Optimization

### Navigation Index (v1.2.0+)

The framework generates a `navigation-index.json` file containing pre-built menu data. This eliminates the need to parse all markdown files when loading the header navigation, resulting in significantly faster page loads for sites with many content items.

### Content Metadata Index (v1.3.0+)

The framework now generates a `content-metadata.json` file containing lightweight metadata for all content items. This allows list pages (HomePage, BlogListPage) to render instantly without parsing individual markdown files.

**Before v1.3.0:** List pages loaded and parsed ALL markdown files to display titles, descriptions, and tags

**After v1.3.0:** List pages load a single small JSON file with pre-extracted metadata

The content metadata index includes:
- Blog posts: slug, title, description, summary, tags, publishDate, author, readingTime, featuredImage
- Projects: slug, title, description, summary, order, tags, url
- Articles: slug, title, description, order, tags, publishDate
- Docs: slug, title, description, order, parentSlug
- Features: slug, title, description, order, icon, iconSvg
- Dynamic sections support

During development (when the metadata index is not available), the framework falls back to loading content directly.

## Open Graph Images

The framework can generate social media preview images (1200x630 PNG) for each content page.

Colors are automatically read from your `theme.css`:
- `--color-accent` - Accent color for highlights
- `--color-background` - Background color

To enable in build:

```xml
<OutWitGenerateOgImages>true</OutWitGenerateOgImages>
```

Requires the Chromium build that Playwright 1.57 uses:

```bash
npx playwright@1.57.0 install chromium
```

## Services

| Service | Description |
|---------|-------------|
| ContentService | Load and parse markdown content |
| ConfigService | Load site configuration |
| NavigationService | Load pre-built navigation index (v1.2.0+) |
| ContentMetadataService | Load pre-built content metadata (NEW in v1.3.0) |
| SearchService | Full-text search with pre-built index |
| MarkdownService | Parse markdown to HTML |
| ThemeService | Theme switching (light/dark) |

## Deployment

### Cloudflare Pages

```yaml
name: Build and Deploy

on:
  push:
    branches: [main]

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v7
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v6
        with:
          dotnet-version: '10.0.x'
      
      - name: Build
        run: dotnet publish -c Release -o publish
      
      - name: Deploy to Cloudflare Pages
        uses: cloudflare/wrangler-action@v4
        with:
          apiToken: ${{ secrets.CLOUDFLARE_API_TOKEN }}
          accountId: ${{ secrets.CLOUDFLARE_ACCOUNT_ID }}
          command: pages deploy publish/wwwroot --project-name=your-site --branch=main
```

## License

Licensed under the Apache License, Version 2.0. See `LICENSE`.

## Attribution (optional)

If you use WitDocs in a product, a mention is appreciated (but not required), for example:
"Built with [WitDocs](https://witdocs.io)".

## Trademark / Project name

"WitDocs" and "OutWit" are used to identify the official project by Dmitry Ratner.

You may:
- refer to the project name in a factual way (e.g., "built with WitDocs");
- use the name to indicate compatibility (e.g., "WitDocs-compatible").

You may not:
- use "WitDocs" as the name of a fork or a derived product in a way that implies it is the official project;
- use the WitDocs logo to promote forks or derived products without permission.
