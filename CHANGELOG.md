# Changelog

All notable changes to the WitDocs packages (OutWit.Docs.Framework,
OutWit.Docs.Generator, OutWit.Docs.Templates) are documented here.

## Framework 2.5.2, Generator 2.5.4, Templates 2.5.6

### Fix (Framework): links in the table of contents that led nowhere

- **Bug:** the table of contents of articles and documentation pages worked out the
  addresses of headings by itself, and they differed from the ones in the page for a
  heading with inline code, punctuation or a repeated name. Such an entry also lost
  the code from its text: "The `Slug` parameter" was listed as "The  parameter".
- **Fix:** the entries take the address and the text from the heading as rendered.
  Over the content of five live sites, broken entries went from 162 to 2. The two
  left are headings inside a `[[FloatingImage]]` block, which is rendered apart from
  the page.
- Documentation pages now follow `tocDepth` from their frontmatter, as articles do.
- An article or a documentation page without headings has no table of contents, and its
  text was squeezed into the 250 pixels meant for it. The text now has the full width.

### Fix (Framework): a wide table moved the whole page on a phone

- A table wider than the screen made the page scroll sideways. It now scrolls inside
  itself, below 768 pixels.

### Fix (Framework): previous and next links of documentation pages

- They were missing when a page was opened by its address, and had no styles. They now
  come from the same list as `DocsIndexPage`, and stand in one column on a phone.

### Fix (Framework, Generator): an embedded component shown as an example

- `[[YouTube ...]]` or any other component inside a code block or inline code was
  treated as a component, and the example came out damaged. The same went for lines
  that start with `import` in a code block. Code is now left as written, in the
  running site and in the static pages.

### Fix (Framework): structured data of posts and articles

- Blog posts had no structured data (JSON-LD), and the running site called them
  `website` in `og:type`, while the static page said `article`. They now have both,
  with the author and the date of the post.
- An article gave today as `datePublished`, a new date on every visit. It now gives
  its `publishDate`, and no date when there is none.

### Fix (Framework): direct links on GitHub Pages

- With `--hosting github` an address that has no static page is answered by `404.html`,
  which remembers the address and opens the home page. Nothing read it back, so the
  visitor stayed on the home page. The address is now restored before the site starts.

### Fix (Generator): social cards that did not exist

- Every static page named a generated card in `og:image`, even when cards were not
  generated, and they are off by default. A link to such a site had no picture in social
  networks. A page now names its card only when the file is there, then
  `seo.defaultImage`, and nothing when that is missing too.
- Lists of pages (`/blog/`, `/docs/`) and the contact page had no picture. They now have
  `seo.defaultImage`.

### Fix (Templates): searching from the header opened an empty search page

- `Pages/Search.razor` did not read the query from the address. An existing site gets
  this by hand: `[SupplyParameterFromQuery(Name = "q")]` on the `Query` parameter of
  `Pages/Search.razor`.
- The sample pages no longer show their title twice.

## Framework 2.5.1, Templates 2.5.5

### Fix (Framework): the title and the canonical link did not follow the page

- **The browser tab kept the title of the first page opened.** `SeoHead` put its
  `<title>` after the one the page was served with, and a browser shows the first.
  Moving around a site changed neither the tab, nor the history, nor a bookmark's
  name. `SeoHead` now uses Blazor's `PageTitle`, which replaces the title.
- **Titles end with the site's name, as in the prerendered page.** `SeoHead` adds
  ` - {siteName}` from `site.config.json`, unless the title already begins or ends
  with that name set apart by a separator ("Blog - My Site", "My Site | Tagline").
  An empty title gives the site's name alone, which is the default of `HomePage`.
- **`BlogPostPage` ended titles with "OutWit"** on every site that did not pass
  `SiteName`. The default is now the site's own name; a name that is passed is used.
- **The canonical link was settled before the content arrived.** A page with its own
  `canonicalUrl` got a second, contradicting link to itself once the site had
  started, and moving from one post to another kept the first post's link. Both, and
  the social image, now follow the page.

## Framework 2.5.0, Generator 2.5.3, Templates 2.5.4

### Fix (Generator): publishing twice gave every page the home page's canonical

- **Bug:** the generator reads `wwwroot/index.html` as the template and writes the
  home page back to the same file. On the next run that file already had an Open
  Graph block, so the generator added none, and every page kept the home page's
  `canonical`, `og:url` and `og:image`. To a search engine the whole site was
  copies of the home page.

  It happened to any site generated twice from the same folder, so to every
  second `dotnet publish` on one machine. A build server publishes from a fresh
  checkout and was not affected.

- **Fix:** the generator first takes out what an earlier run put into the head,
  the Open Graph block and the analytics snippet. Repeated runs give the same
  files, a changed analytics setting reaches the pages, and a site whose
  `index.html` was already overwritten comes out right on the next run.

### Fix (Framework): the first publish of a site had no sitemap.xml and feed.xml

- **Bug:** the generator ran after the build, when the list of files to publish
  was already made. `sitemap.xml` and `feed.xml` were missing from the first
  publish of a fresh checkout, which on a build server is every publish.
- **Fix:** the generator runs at the start of the build, and the files it creates
  join the project's content. They now get compressed copies (`.br`, `.gz`) in the
  first publish too.
- The target is now called `OutWitGenerateContentBeforeBuild` (it was
  `OutWitGenerateContentAfterBuild`). Nothing changes for a site that builds with
  `OutWitGenerateContent=false` and runs the generator itself.

### New (Framework): DocsIndexPage

- `DocsIndexPage` lists the documentation pages in their order, for the `/docs`
  route. The generator already prerendered that list, but there was no component
  to show it in the running site.

### Fix (Templates): a new site showed no documentation, and no content in `dotnet run`

- **`--includeDocsSection true` gave empty pages.** They used `DocsPage` and
  `DocsIndexPage`, which the framework did not have; Razor only warns about that
  (RZ10012). They now use `DocPage` and the new `DocsIndexPage`, and a test checks
  the components of every template page.
- **The menu has the sections the site was created with.** Docs was never in it,
  and Blog stayed there with `--includeBlogSection false`, a link to nowhere.
- **`dotnet run` in a new site showed "No projects found" and "No blog posts
  found".** The list of content files is made by the generator, which did not run in
  Debug builds. `--enableDebugGeneration` is now on by default; it adds a second or
  two to a build.

An existing site gets the template fixes by hand: `DocPage` in `Pages/Docs.razor`,
and `<OutWitGenerateInDebug>true</OutWitGenerateInDebug>` in the project file.

Checked with sites created from the template with three sets of options, on SDK
10.0.404 and 11.0.100: the first and the second publish give the same files, apart
from the build date in `feed.xml`, and each page has its own canonical. Five live
sites generated with the old and the new version are the same.

## Framework 2.4.2, Generator 2.5.2, Templates 2.5.3

### Dependencies: versions with published security fixes

- **YamlDotNet 16.3.0 -> 18.1.2** (Framework, and through it the Generator):
  CVE-2026-142212, a tiny YAML document with a self-referencing anchor can
  exhaust the stack. WitDocs reads the frontmatter of a site's own pages with a
  typed deserializer, and the affected call is `YamlStream.Load`, so a site was
  not open to visitors through it. The update clears the NU1903 warning every
  site build printed.
- **Microsoft.AspNetCore.Components.Web 10.0.2 -> 10.0.16** (Framework), and the
  WebAssembly packages 10.0.11 -> 10.0.16 in the template: CVE-2026-136568,
  denial of service in `Microsoft.Extensions.Validation`. A site that pins
  `Microsoft.AspNetCore.Components.WebAssembly` should move it to 10.0.16 too.
- **Microsoft.SourceLink.GitHub 10.0.102 -> 10.0.111**, used only while the
  packages are built: CVE-2026-62900.

No change in behaviour is expected. Five sites generated with the old and the new
version give the same files, apart from the build date in `feed.xml`, and the 39
pages of omnibuscloud.io show the same text in Chromium.

## Framework 2.4.1, Templates 2.5.2

### Fix (Framework): a long mobile menu ran off the screen and could not scroll

- **Bug:** the mobile menu (the burger panel, also shown in compact mode below
  `header.collapseBreakpoint`) hangs below the sticky header with
  `position: absolute` and had no height of its own. A menu longer than the
  screen ran past its bottom edge, and the entries down there could not be
  reached: scrolling moves the page behind, and the panel stays where it is.

  Found on omnibuscloud.io: on a phone the menu ends below Vision and
  Architecture, and Blog, About and Contact were out of reach. In a browser at
  390×844 the panel ended at 1434px.

- **Fix:** the panel now ends at the bottom of the viewport and scrolls inside
  (`max-height: calc(100dvh - 100%)`, `overflow-y: auto`). The percentage is of
  the header, the panel's containing block, so the rule needs no header height.
  `dvh` follows a phone's browser toolbar, with `vh` as the fallback, and
  `overscroll-behavior: contain` keeps a scroll that reaches the end of the menu
  from moving the page behind it. A menu that fits looks as before.

- **The page behind an open menu stands still.** Otherwise the page kept its own
  scrollbar beside the menu's, and two scrollbars stood side by side. While the
  panel is in the page (it is rendered only when the menu is open),
  `html:has(.header__mobile-menu)` takes the page's overflow away, as the
  lightbox already does, and `scrollbar-gutter: stable` keeps the gutter so the
  header does not shift. The rule sits at 768px in the sheet and at the site's
  `collapseBreakpoint` in the Header's generated style, so a window widened with
  the menu open is never left without a scrollbar. A browser without `:has()`
  keeps both scrollbars, as before.

- Checked in Chromium against omnibuscloud.io with the new sheet in place of the
  old one: at 390×844, 390×600, 1000×650 and 1000×1400 the panel ends at the
  bottom of the viewport and Blog opens from it; with the old sheet it could not
  be clicked. On a local build at 390×844 and 1000×650 (with Windows scrollbars
  shown), the page does not move under an open menu, the header keeps its width,
  the menu scrolls, and the page scrolls again once the menu is closed.

- Sites reference the Framework by an exact version, so each site picks this up
  when its csproj moves to 2.4.1. Templates 2.5.2 creates new sites with 2.4.1.
  The Generator is unchanged.

## 2.5.1

### Fix (Generator): search and lists lost punctuation, and search lost whole sections

- **Bug:** plain text for `search-index.json` and for the prerendered lists (home,
  blog, section pages) was made by deleting every `#`, `*`, `-`, `_`, `(`, `)`,
  `[`, `]`, `>`, `!`, `~` and backtick. "post-quantum" became "post quantum",
  "C#" became "C", and `List<string>()` became `List<string `. The search page
  matches what the visitor typed, so a search for "post-quantum" missed the pages
  about it, and crawlers read the damaged teasers.

- **Bug:** the same code took any text between two `---` lines for frontmatter and
  dropped it, so an article that uses horizontal rules was indexed without its
  middle. One 22,000-character post lost 13,000 characters. Pages on five of our
  six sites were affected.

- **Fix:** the text now comes from the Markdown parser. Only real markup goes away;
  hyphens, brackets and code stay as written. A link leaves its text without the
  address, and a raw HTML block leaves its text without the tags.

- **Changed:** `--search-content-max-length` defaults to 50000 (was 10000). With the
  missing sections back, the old limit cut the end of every long page. On our sites
  the index grows by 13 to 40 KB compressed, and the browser loads it only on the
  search page.

- Sites that install the generator without a version in CI pick this up on their
  next deploy. The Framework package is untouched; Templates is released with it
  for the generator pin.

## 2.5.0

### Feature (Generator — SSG): a page with a cover shares its cover

- **Before:** every generated page pointed `og:image` at the card the generator
  renders for it (`og-images/{folder}-{slug}.png`), even when the page had a cover
  of its own in `featuredImage`. Found on omnibuscloud.io: every blog post there
  has a cover made for it, and links to the posts still showed the generic card
  (title and description on a plain background).

- **Now:** a content page (blog, projects, articles, docs, a content section) with a
  `featuredImage` uses that cover as its `og:image`. A link shared to a social
  network, a messenger or a chat shows the picture the author chose.

- The cover is used only when a preview can show it: a PNG, JPEG, GIF or WebP file,
  given as an absolute `http(s)` URL or as a site path (`/img/blog/cover.png`,
  `img/blog/cover.png` and `./img/blog/cover.png` mean the same file) whose file
  exists in the output directory. Anything else (an SVG, a typo, a path outside the
  site) keeps the generated card, and the generator prints a warning that names the
  page and the reason. File names are URL-escaped; a query string is kept.

- The generator still renders a card for every page: the Framework's runtime
  `SeoHead` (2.4.0) refers to the cards, and pages without a cover keep using them.
  Social networks read only the static HTML, where the cover now is.

- Covers made at 1200×630 (or 2:1, e.g. 1200×600) look best: that is the shape
  every major network shows. Networks cache previews, so a page shared before keeps
  its old preview until the network fetches the page again.

- Existing sites install the generator without a version in CI and pick this up on
  their next deploy. A site without `featuredImage` sees no change. The Framework
  package is untouched; Templates is released with it for the generator pin.

## 2.4.2

### Fix (Generator — SSG): every page ended with "Loading..." for readers that skip CSS

- **Bug:** the generator keeps the template's loading indicator inside `#app`, after
  the prerendered content, so the inline script can show it when JavaScript runs.
  It sat in a `<div class="ssg-loading" style="display:none">`. A browser hides
  that, but a reader that takes the page's text without applying CSS (AI agents,
  link previews, reader services) does not, and every generated page ended with
  the template's "Loading..." text.

  Found on omnibuscloud.io: an agent reading the Schedules & Control page reported
  "Loading..." as the last line of the page.

- **Fix:** the indicator now waits in a `<script type="text/html" class="ssg-loading">`
  block. Text extractors drop script elements, and a browser neither runs nor
  shows a script of that type. The inline script hides the prerendered content
  and inserts the indicator right after the block, so a reader with JavaScript
  sees exactly what it saw before.

- A `</script` inside the template's indicator is escaped in the block (the first
  one would otherwise end it) and restored on the next run, so generating twice
  still produces the same file. A page generated by 2.4.1 or earlier, with the
  indicator in the hidden div, is unwrapped as before and rewritten in the new form.

- Existing sites install the generator without a version in CI, so they pick the
  fix up on their next deploy. The Framework package is untouched.

### Fix (Templates): the generator pin can no longer fall behind

- **Bug:** a new site's `.config/dotnet-tools.json` pins the generator, and the
  pin was written by hand in the template. It fell behind with every generator
  release, and once named a version that did not exist at all (1.4.4, see 2.4.1),
  so a site created right after a fix still built with the bug.

- **Fix:** the Templates project stamps the pin from the Generator project's
  `<Version>` before every build and pack, and fails if it cannot. A tool
  manifest takes an exact version only, so the template now carries the
  generator released with it: 2.4.2 here. Release the two together.

## 2.4.1

### Fix (Generator — SSG): every local build nested another copy of the home page

- **Bug:** the template is read from the output directory's own `index.html`, and
  the home page is written back to that same file. The loading indicator was
  taken from the template's `<div id="app">` verbatim, so on the second run the
  indicator *was* the first run's entire injection, and each run nested another
  copy of the home page inside the last.

  Found on witdatabase.io: after eleven local `dotnet build -c Release` runs its
  `index.html` had grown from 2.6KB to **45.6KB with eleven nested copies** of
  the home page, and was one `git add` away from being committed. CI was never
  affected — it builds from a clean checkout, so it always ran exactly once.

- **Fix:** the indicator is now recovered rather than copied. Every injection
  keeps the original in its `.ssg-loading` div, so unwrapping that as many times
  as it has been wrapped recovers the template's own markup however many times
  the generator has already run over the file. It is trimmed as well, because the
  injection puts a newline either side and otherwise each run would keep the
  previous run's whitespace.

- **Generating twice now produces the same file, byte for byte** — asserted by a
  test, along with one that runs four times and checks a single `ssg-prerender`
  block survives, and one that starts from an already-nested `index.html` and
  checks the stale copies are dropped rather than added to.

- **For a site that already has a nested `index.html`:** running 2.4.1 over it
  repairs it. Nothing to undo by hand.

### Fix (Templates): a site created from the template could not restore its tool

- **Bug:** `templates/witdocs/.config/dotnet-tools.json` pinned
  `outwit.docs.generator` at **1.4.4**, a version that does not exist under that
  package id — 1.4.4 was the last of the pre-rename `outwit.web.generator`. Every
  project created from the template therefore failed `dotnet tool restore`, and
  the manifest the framework's error message points people at was the one thing
  that could not work.
- Pinned to **2.4.1**. `dotnet new witdocs` → `dotnet tool restore` →
  `dotnet build -c Release` now runs through, generation included.

### Templates: versions brought up to date

| Reference | Was | Now |
|---|---|---|
| `outwit.docs.generator` (tool manifest) | 1.4.4 | 2.4.1 |
| `OutWit.Docs.Framework` | 2.0.0 | 2.4.0 |
| `Microsoft.AspNetCore.Components.WebAssembly` | 10.0.1 | 10.0.11 |
| `Microsoft.AspNetCore.Components.WebAssembly.DevServer` | 10.0.1 | 10.0.11 |
| Package version | 2.0.0 | 2.4.1 |

- The template's `.gitignore` gains the prerendered pages — `wwwroot/*/index.html`
  and `wwwroot/*/*/index.html`. It already covered the generated indexes, the
  hosting config and the OG images; the pages themselves were the gap, and they
  are what would otherwise be committed by a new site.

## 2.4.0

### Feature (Framework — content): an image in markdown can be opened at its own size

- **Why:** a documentation screenshot is wider than the column it is shown in.
  witdatabase.io ships 53 frames captured at 1440px and displayed in an article
  column of roughly 740px, so every one of them is a thumbnail whether or not it
  was meant to be one, and the UI text inside is half the size it was taken at.
  The reader had no way to get to the original short of opening the file by hand.
- **What:** a paragraph holding nothing but an image is now rendered as a
  `<figure>` whose picture opens full size in an overlay when clicked. Nothing
  changes in the markdown: `![alt](/images/shot.webp)` is enough.

  ```html
  <figure class="ow-figure">
      <button type="button" class="ow-figure__zoom" aria-label="Open the image at full size: …">
          <img src="…" alt="…" loading="lazy" decoding="async" />
      </button>
      <figcaption class="ow-figure__caption">…</figcaption>
  </figure>
  ```

- **Captions are opt-in, per image**, through the title markdown already has:

  ```markdown
  ![alt text](/images/shot.webp "What the picture shows")
  ```

  With no title there is no `<figcaption>`, so no existing site changes
  appearance. The alt text stays where it belongs, on the image, and is also
  used as the accessible name of the zoom button.

- **Click, not hover.** Hover fires while a reader is scrolling past, cannot be
  dismissed deliberately, does not exist on a touchscreen, and gives no way to
  study the picture once it is up. The overlay closes on `Escape`, on a click
  anywhere outside the picture, and on its own close button; focus returns to the
  image that was clicked.

- **What is not a figure**, because turning these into blocks would break the
  page around them:

  | Markdown | Rendered as |
  |---|---|
  | An image alone in a paragraph | `<figure>`, zoomable |
  | An image in a sentence — a badge, an icon | inline `<img>`, untouched |
  | A linked image `[![…](…)](url)` | the link the author wrote |
  | Two images in one paragraph | two inline `<img>` |
  | An image in a tight list item | inline `<img>` |

- **Implementation.** `ImageZoomExtension` replaces Markdig's `ParagraphRenderer`
  (`Services/MarkdownImageZoom.cs`), the same shape as the existing code-block
  extension. The markup is static, so the generated pages carry the figure and
  the caption for crawlers, and one delegated listener in `framework.js` — beside
  the one for the code copy button — builds the overlay lazily on first use. No
  per-image interop, no component to write, nothing to opt into.
- **Styles** land in `outwit-framework.css`, which had no `img` rules at all
  before this: `.ow-figure`, `.ow-figure__zoom`, `.ow-figure__caption`,
  `.ow-lightbox`. They use the existing tokens, including the `--z-modal` that
  had been reserved and unused. A site that already styles `.prose img` keeps
  winning, since its own stylesheet loads later.
- One of those rules is load-bearing and easy to lose: `.ow-lightbox` is laid out
  with `display: flex`, which outranks the browser's own `[hidden] { display: none }`,
  so without `.ow-lightbox[hidden] { display: none }` the *closed* overlay stays over
  the whole page at opacity 0 and swallows every click. Caught on witdatabase.io,
  where the nav stopped responding after closing a picture. `StylesheetTests` now
  asserts that rule and three others against the shipped sheet.

### Fix (Framework — build): `dotnet build` failed wherever the generator was installed globally

- **Bug:** the content-generation target ran `dotnet witdocs-generate`. That form
  only ever resolves a tool from a local manifest; a globally installed one lives
  on PATH under its own name. No site repository carries a
  `.config/dotnet-tools.json`, so `dotnet build` failed on every one of them with
  "The 'witdocs-generate' tool is missing or errored" even though the tool was
  installed and worked when invoked directly. CI was unaffected, because the
  workflow calls `witdocs-generate` itself.
- **Fix:** when the manifest call fails, the target now retries with the global
  name before reporting the error. Both paths keep their exit code, so a genuine
  generator failure still stops the build with the same message.

### Generator 2.4.0

- Rebuilt against Framework 2.4.0, so generated pages carry the new figure markup.
  No behaviour of its own changed.

## 2.3.4

### Fix (Framework — header): the row overflowed instead of giving way

- **Bug:** nothing in the header row could shrink. The links do not wrap and are
  `white-space: nowrap`, the search field is a fixed 140px, and the only
  responsive rule was the mobile breakpoint at 768px. A site with eight
  top-level entries therefore ran out of room well above that and pushed the
  whole document into a horizontal scroll, clipping the search field and taking
  the theme toggle off-screen with it. Every window between 768px and roughly
  1250px was affected, which covers a maximised 1024x768 laptop and any
  half-screen window on a 1080p display. Found on witdatabase.io.
- **Fix:** the row gives way in stages instead: the container gap, link padding,
  link size and search field tighten, then the search is dropped, then the
  mobile menu takes over.
- **New optional `header.collapseBreakpoint` in `site.config.json`.** How much
  room the row needs depends on the menu, so the width it collapses at is a
  per-site number rather than one constant for everybody. Eight entries with
  dropdowns run out of room around 1000px; three short ones hold on past 700px.

  ```json
  "header": { "collapseBreakpoint": 1000 }
  ```

  Default **1000**, clamped to 480..1600. The other two steps are derived from
  it, so one number configures the whole ladder: the row tightens 300px above it
  and the search is dropped 150px above it. The `Header` component writes the
  rules out, because a media query cannot read a custom property. `SiteConfig`
  gains a `Header` property (`HeaderConfig`).
- **Behaviour change:** the nav now hands over to the burger at the configured
  width, 1000px by default, rather than at a fixed 768px. A site with a short
  menu that wants the old behaviour sets `collapseBreakpoint` to 768. The 768px
  rule stays in the stylesheet as a floor, so a phone always gets the mobile
  menu whatever the site configures.
- `header__container` in `outwit-framework.css` had a fixed `height: 4rem`, which
  clipped anything taller than one row; it is now `min-height`.
- `.header__mobile-menu` is revealed at the new breakpoint too. Its visibility
  lived only in `outwit-framework.css` at 768px, so between 768 and 1000 the
  toggle would have opened nothing.

### Fix (Framework — header): the mobile menu was one flat list

- `header__mobile-link--sub` has always been emitted for a section's pages and
  was styled nowhere, so a section and the pages under it were indistinguishable.
  Sub-entries are now indented and set slightly smaller and quieter.
- Sub-entries also used the old prefix match for their highlight, so the 2.3.3
  fix reached the desktop dropdown but not the mobile menu, where a section, its
  overview and the current page all lit up together. They now use the same
  `IsActiveChild` rule.

## 2.3.3

### Fix (Framework — header): two menu entries highlighted at once

- **Bug:** `IsActive` asked whether the current path *starts with* the link's href,
  so inside a dropdown every ancestor entry lit up alongside the current page. A
  landing section (2.1.0) makes this the normal case: its lead article is served at
  the bare section route, so an "Overview" entry pointing at `/quick-start` matched
  `/quick-start/first-database` and both went green. Found on witdatabase.io.
- **Fix:** dropdown entries now highlight only the **most specific** matching
  sibling. `Header.razor` calls the new `IsActiveChild(parent, child)`, which keeps
  an entry active unless a sibling with a longer matching href describes the page
  better. Top-level items are unchanged and still highlight for everything beneath
  them, so `/blog` stays lit on `/blog/some-post`.
- Matching also became segment-aware and tolerant of the URL's tail: `/blog` no
  longer matches `/blogroll`, trailing slashes on either side are ignored, and a
  query string or fragment (`/search?query=x`) no longer has to be part of the
  prefix. The root is active only on the root, as before.
- `HeaderViewModel` gains `IsActiveChild`, plus `IsMatch` and `IsMostSpecificMatch`
  as internal statics with test coverage. No configuration changes; sites pick the
  fix up by upgrading the package.

- The generator was unchanged in this release and stays at 2.3.2.

## 2.3.2

### Cross-domain canonical URLs (Framework + Generator)

- **New optional `canonicalUrl` in frontmatter.** When the same text is published on
  more than one site, the secondary copy can now point at the primary one:

  ```yaml
  ---
  title: 'Comparing RPC Frameworks in .NET Applications'
  canonicalUrl: 'https://ratner.io/article/comparing-rpc-frameworks-in-dotnet/'
  ---
  ```

  Without it nothing changes — the canonical stays the page's own URL.
- Supported on **blog posts** and **articles** (including dynamic sections, which use
  the article path); those are the types that get syndicated. `BlogPost` and
  `ArticleCard` gain a `CanonicalUrl` property, and `FrontmatterData` carries it.
- Applies to both renderers, so the prerendered HTML and the hydrated SPA agree:
  `BlogPostPage` and `ArticlePage` pass it to `SeoHead`, and `StaticPageGenerator`
  uses it instead of the computed URL for content and section pages.
- **Known limitation:** `sitemap.xml` still lists the page under its own URL. A
  sitemap entry for a page that declares a different canonical is a soft
  inconsistency rather than an error — search engines treat `rel="canonical"` as the
  stronger signal — but `SitemapGenerator` builds URLs from the content index without
  opening the files, so honouring the override there is a larger change and is not
  part of this release.

## 2.3.1

### Fix (Generator — hosting config): stylesheets were cached immutably

- **Bug:** `/css/*` was emitted as `public, max-age=31536000, immutable` for
  Cloudflare, Netlify and Vercel, but a site's stylesheets (`css/site.css`,
  `css/theme.css`) carry **no content hash** in their names. `immutable` tells the
  browser never to revalidate, so anyone who had loaded the site before a style
  change kept the old stylesheet against the new markup — for up to a year — while
  a first-time visitor saw the site correctly. Found on witrpc.io after a redesign:
  the hero's code block rendered centred because the rule that left-aligns it did
  not exist in the cached css.
- **Fix:** `/css/*` is now `no-cache` (stored, but revalidated — a 304 when
  unchanged), the same treatment the boot loaders got in 1.4.2–1.4.4 for exactly
  this reason. `immutable` now applies only to content-hashed assets
  (`_framework/*.wasm`, `_framework/*.dat`) and `/images/*` keeps its bounded
  `max-age=86400`.

### Fix (Generator — hosting config): Vercel pinned the boot loaders too

- The stale-app fix of 1.4.2–1.4.4 reshaped the Cloudflare and Netlify rules but
  left `vercel.json` with a single broad `/_framework/(.*)` marked immutable, which
  also covers the stable-named `dotnet.js` and `blazor.webassembly.js` — the exact
  files that release was about. Vercel now follows the Cloudflare shape: the two
  boot loaders are `no-cache` and hashed assets are marked by extension
  (`*.wasm`, `*.dat`), so no broad rule exists and rule precedence never matters.

- Framework was unchanged in this release and stayed at 2.3.0.

> After upgrading the generator and redeploying, purge the CDN cache once so the
> edge stops serving the previously-immutable stylesheet. Returning visitors whose
> browser already cached the old css will keep it until its year expires unless the
> site also changes the stylesheet URL (e.g. `css/site.css?v=2`) once.

## 2.3.0

### Analytics — opt-in tracker snippet injection (Generator + Framework)

- **New opt-in `analytics` section in `site.config.json`.** When `scriptUrl` and
  `websiteId` are both set, the generator injects a provider-agnostic tracker
  snippet before `</head>` of every prerendered page (including the root
  `index.html`):
  `<script defer src="{scriptUrl}" data-website-id="{websiteId}" ...></script>`.
- Optional `domains` (rendered as `data-domains` — drops events from
  localhost/previews client-side) and `excludeSearch` (rendered as
  `data-exclude-search`, **default true** — path-only tracking, query strings never
  leave the browser).
- The contract is deliberately minimal (script URL + website id + data attributes),
  so the analytics backend can be swapped — e.g. self-hosted Umami today, another
  collector tomorrow — by changing two config values, or nothing at all if the
  backend keeps the same script path.
- When the section is absent or incomplete the feature is a no-op — nothing is
  injected, zero payload cost.
- `SiteConfig` gains an `Analytics` property (`AnalyticsConfig`).

## 2.2.2

### IndexNow — opt-in verification key file (Generator + Framework)

- **New opt-in SEO feature.** Set `seo.indexNowKey` in `site.config.json` to a public
  IndexNow key (a–z, A–Z, 0–9, dash; 8–128 chars) and the generator writes the required
  `{key}.txt` verification file to the site root next to `sitemap.xml`/`robots.txt`.
  When the key is unset the feature is a no-op — nothing is emitted.
- The generated `sitemap.xml` is the URL source for the deploy pipeline's IndexNow
  submission step (Bing, Yandex, Seznam, Naver participate; Google does not).
- `SeoConfig` gains an `IndexNowKey` property (nullable, off by default).

## 2.2.1

### OG images — fix content-page `og:image` for singular routes (Generator + Framework)

- **Bug:** content pages in a section whose route is singular but whose folder is
  plural (`projects` → `/project/{slug}`, `articles` → `/article/{slug}`) pointed
  `og:image` at `project-{slug}.png` / `article-{slug}.png`, but `OgImageGenerator`
  names the file after the folder — `projects-{slug}.png` / `articles-{slug}.png`.
  The referenced image did not exist, so social share previews (Facebook, LinkedIn,
  Slack, WhatsApp, Twitter) showed a broken/empty image. `blog` and `docs` were
  unaffected (their route prefix equals the folder name). This is the two-segment
  companion to the 2.2.0 landing-page fix.
- **Generator:** `StaticPageGenerator` now emits an explicit `og:image` override
  (`/og-images/{folder}-{slug}.png`) for content pages instead of auto-detecting it
  from the singular canonical URL.
- **Framework:** `SeoHeadViewModel` maps the singular route prefix to the plural
  folder name (`project` → `projects`, `article` → `articles`) when resolving the
  runtime `og:image`.

## 2.2.0

### OG images — follow the site's default theme + per-landing image (Generator)
- OG images now render in the site's **default theme** instead of always dark:
  `defaultTheme: "light"` → light background, dark text, the `logo-light` artwork;
  `dark` (default) → the previous dark treatment. Colors (background, accent, text)
  are read from the matching `theme.css` scope (`:root` vs `[data-theme="dark"]`);
  the OG HTML template's text colors are now themed (`{{TEXT_COLOR}}`/`{{DESC_COLOR}}`/
  `{{URL_COLOR}}`).
- **Landing pages get their own OG image.** A section lead page served at the short
  route (`/{route}/`, see 2.1.0) now references its generated
  `og-images/{section}-{slug}.png` instead of falling back to the default image (its
  single-segment canonical URL previously defeated the URL-based lookup).

### Footer — Reddit social icon

- `SocialIcon` now renders the official **Reddit** logo for `platform: "reddit"`
  (footer `socialLinks`). Previously unknown platforms (incl. reddit) fell back to
  the generic globe icon. Other platforms unchanged; unknown ones still fall back
  to the globe (handy for a generic "portal"/website link).

## 2.1.0

### Sections — short "landing" URLs (opt-in)

- New `ContentSectionConfig.LandingPage` (bool, default `false`). When `true`, a
  dynamic section's **lead (first) page** is served at the short section route
  itself (`/{route}/`) instead of `/{route}/{lead-slug}/`, and no card-listing
  page is generated for the root; the remaining pages keep `/{route}/{slug}/`.
  Each page then has exactly **one canonical URL**, so the human-navigable paths
  match the sitemap/search-index. Ordering uses the usual `NN-` filename prefixes
  (the lead is the lowest-ordered file).
- Applies across the generator: static HTML (`StaticPageGenerator`), `sitemap.xml`
  (`SitemapGenerator`) and `search-index.json` (`SearchIndexGenerator`) all emit
  the canonical `/{route}/` for the lead and `/{route}/{slug}/` for the rest.
- Backward compatible: sections without `landingPage` keep the previous behavior
  (listing root + every page under `/{route}/{slug}/`). No change for existing
  sites until they opt in.
- Tip: give the lead page `showInMenu: false` so the section's auto dropdown lists
  only the sub-pages (the lead is reached via the top-level menu item itself).

> Publish **OutWit.Docs.Framework** then **OutWit.Docs.Generator** 2.1.0 (the
> generator tool depends on the framework package); consumer sites pick up the new
> URLs on their next generate/deploy.

## 2.0.0

### Breaking — rebrand OutWit.Web → OutWit.Docs (WitDocs)

- **Package IDs renamed**: `OutWit.Web.Framework` → `OutWit.Docs.Framework`,
  `OutWit.Web.Generator` → `OutWit.Docs.Generator`, `OutWit.Web.Templates` →
  `OutWit.Docs.Templates`. The old `OutWit.Web.*` packages remain published (1.x) but
  are deprecated; migrate `PackageReference`s to `OutWit.Docs.*`.
- **CLI tool command** renamed `outwit-generate` → `witdocs-generate`
  (tool package `OutWit.Docs.Generator`, manifest id `outwit.docs.generator`).
- **Template** short name `outwit-web` → `witdocs` (`dotnet new witdocs`).
- Root namespaces/assemblies moved `OutWit.Web.*` → `OutWit.Docs.*`; the framework
  build props file is now `build/OutWit.Docs.Framework.targets`.
- **Unchanged on purpose:** the MSBuild property surface (`OutWitHostingProvider`,
  `OutWitGenerateContent`, …) keeps its `OutWit*` prefix, so consumer csproj/CI need
  no property changes — only the `PackageReference`, tool install, and `@using`.

## 1.4.4

### Fixes (Generator — hosting config)
- Definitive stale-app fix. Cloudflare `_headers` does **not** let a specific rule
  override a wildcard for the same header (regardless of order — confirmed on
  prod), so any `/_framework/* immutable` rule re-pinned the boot loaders.
  Removed the broad wildcard: hashed assets are now cached `immutable` by
  extension (`*.wasm`, `*.dat`), and `dotnet.js` / `blazor.webassembly.js` are
  `no-cache` with no conflicting rule. (Supersedes 1.4.2/1.4.3.)

## 1.4.3

### Fixes (Generator — hosting config)
- Attempted ordering fix (specific rules before the wildcard). Cloudflare ignored
  it — superseded by 1.4.4, which drops the conflicting wildcard entirely.

> After upgrading the generator and redeploying, purge the CDN cache once to
> evict the previously-immutable boot files.

## 1.4.2

### Fixes (Generator — hosting config)
- Stop marking the stable-named Blazor boot entry points (`dotnet.js`,
  `blazor.webassembly.js`) as `immutable`; they change every deploy, and the
  year-long immutable cache pinned the SPA to a stale build. (Superseded by 1.4.3,
  which fixes the rule ordering so this actually applies.)

## 1.4.1

### Fixes (Framework)
- Code blocks no longer render with large top/bottom gaps. The page content
  styles (`.blog-post__content pre` / `.article-content__body pre`) load after the
  framework CSS and re-added a nested box with `margin: 1.5rem 0`; the code-block
  `pre` rule now outranks them so the wrapper alone frames the code.

## 1.4.0

### Code blocks (docs-parity)
- **Syntax highlighting** for fenced code blocks, done in C# at render time
  (ColorCode) — appears in both the static (SSG) and live output, with no
  client-side highlighter and no flash. Theme-aware token colors (light/dark).
  Supported: C#, JS, TS, JSON, HTML, XML, CSS, SQL, PowerShell, Python, C/C++,
  Java, F#, VB, PHP; unknown languages fall back to plain escaped code.
- **Copy button** on every code block (a single delegated listener in the
  framework JS; the author writes no JS).

### SEO
- **Trailing-slash canonical consistency**: canonical, og:url, sitemap `<loc>`,
  RSS `<link>`/`<guid>` and the pre-rendered internal links all point to the final
  200 URL (with trailing slash) instead of the URL that 308-redirects.
- **No-JS-readable content**: pre-rendered content is now visible without
  JavaScript (and to crawlers from source); a tiny inline script swaps in the
  loading indicator only when JS is available. Removed the "JavaScript Required"
  noscript dead-end (wrong signal for an SSG site; could leak into snippets).

## 1.3.8

### Templates
- The template's `index.html` now paints the theme background via a tiny inline
  `<style>` before external CSS loads, eliminating a white flash on first paint
  (the theme stylesheet is pulled in via `@import`, which loads after the initial
  render). Keep the inline colors in sync with `css/theme.css --color-background`.
- The same inline `<style>` fades the layout (`.site-wrapper`) in on first render,
  smoothing the moment Blazor hydrates (no abrupt header/footer flash).

Templates only; Framework (1.3.5) and Generator (1.3.7) unchanged. The same
one-line fix was applied to the existing sites' `index.html`.

## 1.3.7

### Static site generation (Generator)
- Eliminated the flash of unstyled/unhydrated content on load: the generator now
  keeps the template's loading indicator visible and places the pre-rendered
  content in a `hidden` block. Crawlers still read it from the HTML source (and
  JS-capable bots render the real SPA), while users only ever see the spinner and
  then the hydrated UI. Supersedes the 1.3.6 approach (which rendered the cards
  visibly and could briefly show them before CSS/hydration).

Generator and Templates only; Framework is unchanged at 1.3.5. Existing sites
pick up the fix on their next deploy (they install the generator tool at
`latest`); no site project changes are required.

## 1.3.6

### Static site generation (Generator)
- First attempt at fixing the home/list prerender flash by emitting the live
  `.projects-list` / `.content-card` markup. Superseded by 1.3.7 (hidden block +
  visible spinner), which removes the flash entirely.

Generator and Templates only; Framework unchanged at 1.3.5.

## 1.3.5

### SEO / static site generation
- **Home page is now pre-rendered** for crawlers (site header + project list +
  recent posts with internal links). Previously the root page served only the
  empty SPA shell, so search engines saw "Loading…".
- Section list pages (blog/articles/docs/custom sections) are pre-rendered with
  real links; `contact`/`search` always emitted; empty sections skipped.
- Fixed static-page corruption: the `#app` content is now replaced with a
  depth-counting matcher instead of a non-greedy regex that broke on nested
  `<div>`s (e.g. the loading indicator), which left orphaned markup.
- The generator now reuses the framework's Markdig pipeline, so static HTML
  matches the live app (auto heading ids/anchors, task lists, emoji, frontmatter).
- sitemap.xml and RSS now XML-escape URLs; JSON-LD escapes `<` to avoid
  `</script>` breakout.

### Extensibility
- **Custom markdown components**: register your own component with
  `services.AddContentComponent<TComponent>("Name")` and embed it in markdown as
  `[[Name ...]]` — no framework changes required. Built-ins (YouTube, Svg,
  FloatingImage) still work and can be overridden by name.
- Static site generation degrades embedded components gracefully (block
  components keep inner content, self-closing are removed).

### Security
- `SiteConfig.AllowRawHtml` (default `true`) — set to `false` to strip raw HTML
  (e.g. `<script>`) from rendered markdown with no extra dependency / payload.
- YouTube embeds encode their attributes; sitemap/RSS/JSON-LD escaping (above).

### Reliability / performance
- Content loaders fetch a section's files in parallel (was serial), removing the
  per-file round-trip bottleneck.
- Markdown is no longer rendered twice per file (added `GetFrontmatter<T>`).
- Fixed a race in `GetDocsAsync` (now locked) and a shared-counter race in the
  singleton `ContentParser`.
- The generator returns a non-zero exit code on fatal failure (was always 0).
- YAML / site.config parse failures are logged instead of silently swallowed.

### Build / tooling
- The project template ships a local tool manifest (`.config/dotnet-tools.json`)
  pinning the generator, and the targets run `dotnet tool restore` automatically,
  so `dotnet new witdocs` + `dotnet build -c Release` works without a global
  tool install. Build emits an actionable error if the tool is missing.
- The template now ships a `.gitignore` that excludes generated content/SEO
  assets (sitemap, search index, feed, og-images, hosting config).

### CI
- Fixed `test.yml` (referenced a non-existent `OutWit.sln`; now `OutWit.slnx`).
- Fixed a typo that prevented symbol packages from being pushed; `publish`/`pack`
  now run the test suite as a gate.

### Tests
- Added `ContentService` tests (fake `HttpMessageHandler`), an end-to-end
  generation-pipeline integration test, component-registry and SSG-degradation
  tests, and markdown raw-HTML policy tests. 153 tests total.

## 1.3.4 and earlier

See git history. 1.3.x introduced pre-built navigation/metadata indices, direct
single-item loading, debug-mode generation, and skeleton loading components.
