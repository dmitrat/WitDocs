# OutWit.Docs.Templates

Part of [WitDocs](https://witdocs.io) — project templates for creating static documentation/content sites with the WitDocs framework.

## Installation

```bash
dotnet new install OutWit.Docs.Templates
```

## Usage

### Create a new site

```bash
# Basic usage
dotnet new witdocs -n MySite

# With all options
dotnet new witdocs -n MySite \
  --siteName "My Awesome Site" \
  --siteDescription "Docs and guides for My Awesome Site" \
  --baseUrl "https://mysite.com" \
  --authorName "John Doe" \
  --accentColor "#FF6B6B" \
  --githubUrl "https://github.com/johndoe" \
  --twitterHandle "@johndoe" \
  --hostingProvider cloudflare
```

### Available Options

| Option | Description | Default |
|--------|-------------|---------|
| `--siteName` | Display name of your site | My Site |
| `--siteDescription` | Description for SEO / social sharing | Welcome to my site |
| `--baseUrl` | Base URL (e.g., https://example.com) | https://example.com |
| `--authorName` | Author name for copyright | Your Name |
| `--accentColor` | Primary accent color (hex) | #007CF0 |
| `--githubUrl` | GitHub profile/repo URL | (empty) |
| `--twitterHandle` | Twitter handle | (empty) |
| `--hostingProvider` | Target hosting (cloudflare/netlify/vercel/github/none) | cloudflare |
| `--includeDocsSection` | Include docs pages | false |
| `--includeBlogSection` | Include blog pages | true |
| `--includeProjectsSection` | Include projects pages | true |
| `--enableDebugGeneration` | Generate content indices in Debug builds too, so `dotnet run` shows the content | true |

### Run your site

```bash
cd MySite
dotnet run
```

### Build for production

```bash
dotnet publish -c Release
```

The template ships a local tool manifest (`.config/dotnet-tools.json`) pinning the
generator, so a Release build restores and runs it automatically — **no global
`dotnet tool install` required**. It also includes a `.gitignore` that excludes the
generated SEO/content assets.

## Project Structure

```
MySite/
  Pages/
    Index.razor
    Blog.razor
    BlogPost.razor
    Project.razor
    Contact.razor
    Search.razor
  wwwroot/
    content/
      blog/
      projects/
    css/
      theme.css
      site.css
    images/
    site.config.json
    index.html
  Program.cs
  MySite.csproj
```

## Customization

1. **Colors**: Edit `wwwroot/css/theme.css`
2. **Navigation**: Edit `wwwroot/site.config.json`
3. **Content**: Add markdown files to `wwwroot/content/` folders
4. **Logo**: Replace `wwwroot/images/logo-light.svg` and `wwwroot/images/logo-dark.svg`

Guides and reference: [witdocs.io/docs](https://witdocs.io/docs/).

## What's New

See the [changelog](https://github.com/dmitrat/WitDocs/blob/main/CHANGELOG.md).

## Uninstall

```bash
dotnet new uninstall OutWit.Docs.Templates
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
