# Performance: Unpoly.Blazor + Unpoly.Blazor.Shadcn

Measured on 2026-12-25. Every number here was measured, unless it is marked **(from code)**,
**(cited)** or **(estimate)**. Nothing here says this stack is faster than anything beyond the
exact cases in the tables.

## Summary

- **HTML is the biggest payload, and ASP.NET's default compression level does badly on it.** With
  50 table rows: 329 KB raw, 32.5 KB with Brotli `Fastest` (the default), 3.5 KB with `Optimal`.
- **Per-row components are what make HTML and swaps expensive.** A `DropdownMenu` in every row is
  about 60% of the HTML and most of the compiler time.
- **`ui.js` is one file** of 69 KB (Brotli). A simple page executed about a quarter of it.
- **A fingerprinted `@Assets[...]` URL for `unpoly.min.js` was served uncompressed** (179 KB).
- **`up-preload` with `autoCache = false` sends two requests and saves nothing.** Nexora's admin
  is configured this way.

## How it was measured

| | |
|---|---|
| Machine | Intel i5-1135G7 (8 threads), 32 GB RAM, Windows 11, "Balanced" power plan |
| Software | .NET SDK 11.0.100 targeting `net10.0`, Node 24.15.0, Chromium 161 (Playwright), Unpoly 3.14.3 |
| Source | Commit `46e3d04`. The working tree was being edited while this ran, see "Limits" |
| Network | Loopback. "Slow" = CPU 4× slower, 150 ms RTT, 1.6 Mbps down (Chrome DevTools emulation) |

**Test page.** A small static SSR host, not the demo: four stat cards, a filter form (`Input`,
`Select`, `Checkbox`, `Switch`, `Button`, `Dialog`), `Tabs`, and a table of N rows, each with a
`Checkbox`, a `Badge` and a three-item `DropdownMenu`. No database.

**React counterpart.** The same page built from the shadcn/ui `.tsx` files vendored in
`upstream/`, React 19.3, `radix-ui` 1.9, bundled with esbuild (minified, production), served by a
30-line Node server with `renderToString` + `hydrateRoot` (SSR) or an empty shell (CSR). Both
sides used the same compiled CSS file. Icons were inline SVG stubs, not `lucide-react`, which
slightly favours React. **This is not Next.js**: no React Server Components, streaming or code
splitting was measured.

The harness lived in a temporary directory and is not in this repository.

## Asset sizes

Bytes ÷ 1000. gzip level 9, Brotli level 11.

| File | Raw | gzip | Brotli | When it loads |
|---|---:|---:|---:|---|
| `ui.js` | 299.8 | 83.5 | 69.4 | every page |
| `ui.min.js` (regenerated 2026-12-25) | 118.7 | 35.4 | 30.9 | only if you link it |
| `unpoly.min.js` | 179.2 | 59.6 | 50.6 | every page |
| `toastify.js` | 15.6 | 3.9 | 3.2 | if linked |
| `ui.safari15.css` | 94.5 | 9.4 | 6.9 | if linked |
| five `compat/*.js` together | 44.1 | 15.5 | 13.3 | if linked, parser-blocking in the demo |
| `airdatepicker` JS + CSS | 68.6 | 17.1 | 15.2 | if linked |
| `motion.js` | 143.9 | 47.7 | 42.4 | lazy |
| `cropper.min.js` | 37.4 | 12.2 | 10.8 | lazy |
| `qrcode.min.js` | 19.9 | 7.1 | 6.1 | lazy |
| `shiki.js` | 9 337.5 | 1 619.2 | **1 054.0** | lazy, first `CodeBlock` |
| `echarts.min.js` | 1 034.1 | 335.4 | 271.6 | lazy, first chart |
| `maplibre-gl.js` | 803.1 | 211.5 | 174.8 | first map |
| demo `app.css` (committed) | 360.6 | 48.8 | 37.2 | demo only |
| Nexora `app.css`, per head | 244–274 | 39–44 | 31–35 | every page |

A Windows checkout has CRLF line endings; `ui.js` above is the LF size.

**CSS by what Tailwind scans** (the test page, minified, Brotli):

| `@source` | Raw | Brotli |
|---|---:|---:|
| all of `Components/**` + `ui.js` (the documented wiring) | 215.9 | 27.7 |
| all of `Components/**`, no `ui.js` | 215.0 | 27.5 |
| only the ~35 component files used + `ui.js` | 86.7 | 14.0 |
| nothing from the library's components (tokens and base only) | 55.9 | 9.8 |

So the documented glob doubles the compressed CSS of a page that uses about ten component
families. `ui.js` costs almost nothing in CSS and must stay in `@source`.

**JavaScript executed** on the test page (Chrome coverage, 50 rows): 73 of 295 thousand
characters of `ui.js`, 46 of 179 thousand of `unpoly.min.js`.

## First load, compared with React

Cold cache, median of 7. HTML was Brotli-compressed on both sides (Blazor `Optimal`, React
level 4). "Ready" means: Blazor, `ui.js` has built the `Select` trigger; React, the first
`useEffect` after hydration or render has run. TBT is the sum of long-task time over 50 ms.

**Fast profile** (loopback, no throttling)

| Rows | Page | FCP ms | Ready ms | TBT ms | HTML br KB | JS br KB |
|---:|---|---:|---:|---:|---:|---:|
| 50 | Blazor + Unpoly | 324 | 350 | 0 | 3.8 | 122 |
| 50 | React SSR | 336 | 446 | 103 | 4.3 | 112 |
| 50 | React CSR | 508 | 446 | 176 | 0.3 | 112 |
| 200 | Blazor + Unpoly | 396 | 710 | 47 | 3.8 | 122 |
| 200 | React SSR | 532 | 943 | 325 | 7.3 | 112 |
| 200 | React CSR | 692 | 593 | 389 | 0.3 | 112 |
| 1000 | Blazor + Unpoly | 832 | 2290 | 482 | 3.9 | 122 |
| 1000 | React SSR | 1192 | 3103 | 1618 | 21.1 | 112 |
| 1000 | React CSR | 1848 | **1571** | 1483 | 0.3 | 112 |

**Slow profile**

| Rows | Page | FCP ms | Ready ms | TBT ms |
|---:|---|---:|---:|---:|
| 50 | Blazor + Unpoly | 1272 | 2173 | 344 |
| 50 | React SSR | 1576 | 2626 | 1250 |
| 50 | React CSR | 2908 | 2658 | 1454 |
| 200 | Blazor + Unpoly | 1276 | 2947 | 601 |
| 200 | React SSR | 2532 | 4016 | 2122 |
| 200 | React CSR | 3700 | 3255 | 2398 |

1000 rows on the slow profile is not reported: the browser crashed or timed out before the run
finished.

How to read it:

- Against React SSR on these pages, Blazor + Unpoly reached ready sooner and blocked the main
  thread less in every row of both tables. FCP was sooner too, except at 50 rows unthrottled, where
  324 and 336 ms are the same within noise. It shipped about 10 KB **more** compressed JavaScript.
- At 1000 rows React **CSR** was ready before Blazor (1571 vs 2290 ms).
- The DOMs differ. Blazor renders every closed dropdown's content (20 105 elements at 1000 rows);
  Radix renders it only when opened (12 068 elements). Radix also attaches behaviour to closed
  menus through React, not the DOM.
- The rows are nearly identical, so Brotli compresses them unrealistically well. Real rows will
  compress worse, on both sides.
- Only first load is compared. **Interaction cost after load, navigation and memory were not
  compared.**

**The same Blazor page before two fixes** (`@Assets` URL for Unpoly, no response compression),
50 rows, slow profile: FCP 3148 ms, ready 3745 ms, 609 KB transferred. After: 1272 ms,
2173 ms, 155 KB.

## Server: TTFB and full page vs fragment

Loopback, keep-alive, 100 sequential requests after 30 warm-up, **no compression**, no database.

| Rows | Response | TTFB median / p90 ms | Raw KB | br level 4 KB |
|---:|---|---:|---:|---:|
| 50 | Blazor full page | 41 / 62 | 329.1 | 3.6 |
| 50 | Blazor fragment (`X-Up-Target`) | 25 / 46 | 328.2 | 3.2 |
| 50 | React SSR (Node) | 53 / 80 | 186.8 | 4.1 |
| 200 | Blazor full page | 40 / 63 | 1 266.5 | 3.8 |
| 200 | Blazor fragment | 33 / 56 | 1 265.6 | 3.5 |
| 200 | React SSR | 233 / 399 | 702.7 | 7.1 |
| 1000 | Blazor full page | 380 / 563 | 6 269.1 | 3.9 |
| 1000 | Blazor fragment | 404 / 658 | 6 268.2 | 3.6 |
| 1000 | React SSR | 502 / 1201 | 3 456.3 | 20.9 |

The timings are noisy (a laptop, one run). Treat differences under about 2× as noise.

**A fragment response is not a small response.** `<UpChrome>` skips only what you wrap in it. Here
that was the head and a one-line header: under 1 KB. Its real value is that wrapped components are
never initialised, so their queries never run. The page body still renders in full, whatever the
client targets.

## The browser: swaps and compilers

Time for one swap with the HTML already in memory (no network), median of 15:

| Rows | DOM elements | `replaceWith` only | `up.render('.content')` | `up.render` of the stat cards only |
|---:|---:|---:|---:|---:|
| 10 | 305 | 10 | 18 | 7 |
| 50 | 1 105 | 30 | 55 | 13 |
| 200 | 4 105 | 107 | 168 | 30 |
| 1000 | 20 105 | 564 | 955 | 138 |
| 50, CPU 4× | 1 105 | 305 | 542 | 107 |
| 1000, CPU 4× | 20 105 | 4 913 | 8 101 | 1 655 |

`up.render` includes parsing the response; `replaceWith` does not. The difference is therefore
parsing plus Unpoly plus compilers, not compilers alone. All columns include layout.

Compilers alone (`up.hello` on the inserted fragment), 1000 rows: 230–300 ms in a profiler run,
up to 760 ms in another run on a busier machine. About half is `querySelectorAll`:
`ui.js` registers some 74 selectors and Unpoly scans the fragment once for each. On this page only
11 of them matched anything.

| Rows | Per-row dropdown | HTML characters | DOM elements | `up.hello` ms |
|---:|---|---:|---:|---:|
| 200 | yes | 1 268 000 | 4 086 | 37 |
| 200 | no | 490 000 | 1 886 | 10 |
| 1000 | yes | 6 276 000 | 20 086 | 297 |
| 1000 | no | 2 381 000 | 9 086 | 47 |

## Preload and cache

Following a link with 150 ms RTT and 1.6 Mbps, 50 rows, median of 9:

| | ms from click to swapped |
|---|---:|
| no preload | 286 |
| `up.link.preload` 300 ms before the click | 57 |
| second visit, from Unpoly's cache | 84 |

The server ran with `Optimal` compression here.

**With `up.network.config.autoCache = () => false`, preloading is wasted.** Preload followed by a
click sent **2** requests; with the default it sent 1.

## Bottlenecks found

| Area | Finding | Evidence |
|---|---|---|
| HTML compression | `Fastest` Brotli is 9× larger than `Optimal` at 50 rows, 160× at 1000 (synthetic rows) | measured |
| `unpoly.min.js` | `@Assets["_content/Unpoly.Blazor/unpoly.min.js"]` served 179 KB with no `Content-Encoding`. The plain URL served 50.6 KB with `br`. `ui.js`, from a project reference, was compressed on both URLs | measured, NuGet package 0.1.0 on SDK 11.0.100 |
| Cache headers | Plain `_content/...` URL: `Cache-Control: no-cache` (a revalidation on every full page load). Fingerprinted URL: `max-age=31536000, immutable` | measured with `MapStaticAssets` |
| `?v=` stamps | A query string does not change which endpoint is served, so it keeps `no-cache` | from code |
| Demo host | `UseStaticFiles`, so no precompressed assets and no `Cache-Control`. `<UnpolyHead />` loads Unpoly parser-blocking and unversioned | from code, demo not measured at runtime |
| `up-preload` in Nexora admin | Sidebar links have `up-preload`, `autoCache` is `false`. Each hover renders a page, with its database queries, that the click then renders again | behaviour measured on the test page; Nexora itself not measured |
| `ui.js` | One file, every compiler, on every page | measured |
| Lazy vendors | Shiki, ECharts, Motion, Cropper, QR load only when used. Shiki alone is 1 MB compressed | from code and sizes |
| CSS | The `Components/**` glob ships every component's classes | measured |
| Scripts in `<head>` | Unpoly is render-blocking in Nexora's heads and in `<UnpolyHead />` | from code |

## Guide

### 1. Compress HTML properly

```csharp
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
builder.Services.Configure<BrotliCompressionProviderOptions>(
    o => o.Level = CompressionLevel.Optimal);
```

On the test page `Optimal` moved the median server time from 20 to 30 ms at 50 rows and from 42 to
66 ms at 200, and made no difference at 1000. Measure your own pages: real HTML is less
repetitive, so the gain will be smaller **(estimate)**. `EnableForHttps` has a known risk (BREACH)
when a compressed response holds both a secret and attacker-controlled text.

### 2. Serve assets compressed and immutable

```razor
<script src="@Assets["_content/Unpoly.Blazor.Shadcn/ui.js"]" defer></script>
<script src="_content/Unpoly.Blazor/unpoly.min.js"></script>  @* plain: see the table above *@
```

Use `app.MapStaticAssets()`. After publishing, check the headers yourself; the result depends on
where the file comes from:

```bash
curl -sD - -o /dev/null -H 'Accept-Encoding: br' http://localhost:5000/_content/Unpoly.Blazor/unpoly.min.js
```

### 3. Keep the DOM small

This has a larger effect than target size.

- Paginate. 50 rows is cheap; 1000 rows costs about a second per swap on this laptop, and eight
  seconds at 4× CPU slowdown.
- Do not put a `DropdownMenu` in every row if a link to the detail page will do. A server-rendered
  menu opened as an Unpoly overlay (`up-layer="new popup"`) costs nothing until clicked
  **(estimate: not measured)**.
- Use `ui.js`-backed components (`Select`, `Combobox`, `DatePicker`) in rows only when a native
  control will not do.

### 4. Target the smallest thing that changed

`up-target=".order-row-17"` instead of `.content` cuts browser work (table above: 955 → 138 ms in
a 1000-row document). It does **not** cut server work or bytes. To do that, read the target on the
server and skip the rest:

```razor
@if (Ctx.UpWantsAny(".order-table"))   @* renders for full pages too *@
{
    <OrderTable />
}
```

Keep `Vary: X-Up-Target` on such responses, which `UseUnpoly()` sets.

### 5. `<UpChrome>`

Wrap the head, the navigation, and anything with its own queries. Declare what outside links may
target with `Provides`, or the swap finds nothing. Keep `<HeadOutlet />` outside. It saves
queries first and bytes second.

### 6. Preload and cache

- `up-preload` only where `autoCache` allows the response to be cached. Otherwise remove it.
- Unpoly's cache holds a response for a short time before revalidating (15 s by default). For
  private or fast-changing pages, exclude them from `autoCache` **and** do not preload them.
- Preload is a real request with real queries. On a database far away, preloading a heavy page on
  hover costs the same as visiting it.

### 7. `Vary` and HTTP caching

`UseUnpoly()` adds `Vary: X-Up-Target, X-Up-Version, X-Up-Mode, X-Up-Context`, because the body
depends on them. Before any CDN or `OutputCache`:

- Honour that `Vary`, or one visitor's fragment will be served as another's full page. Add `Host`
  for multi-tenant sites, and `Cookie` or `private, no-store` for anything personal. Nexora does
  this in `HardeningExtensions.ApplyCacheHeaders`.
- Many distinct targets mean many cache variants. Check the hit rate.
- On the test host the same `Vary` also appeared on static files. Harmless for the browser; check
  that your CDN does not split asset cache keys on it.

### 8. Lazy loading

`ui.js` already loads Shiki, QR, Motion, Cropper, Video.js and ECharts on first use; keep them out
of the layout. The reverse also matters: Nexora's admin links `qrcode.min.js` on every page,
although `ui.js` would fetch it when a QR code appears **(from code)**. For server content below
the fold, use `up-defer="reveal"`, with a placeholder of the same size.

### 9. Prerender

Static SSR is already rendered on each request. For pages that are the same for everyone (docs,
marketing), ASP.NET output caching removes the render time; follow section 7. Nothing was measured
here.

### 10. Round trips to the database

For a real application this usually outweighs everything above. These figures come from Nexora's
`CLAUDE.md` and were **not re-measured** **(cited)**: about 125 ms floor per statement to a remote
Postgres, and an admin dashboard that went from 2000 ms to 161 ms by running six independent
queries in parallel, each on its own `DbContext` from `IDbContextFactory`.

- Never `await` two independent queries one after the other.
- Do not fetch an aggregate to compute a scalar.
- Put queries for chrome inside `<UpChrome>` so fragment requests skip them.
- `AsSplitQuery` trades duplicate rows for extra round trips; use it on lists.

## Proposed improvements

Ordered by measured benefit for the effort. Effort is an **(estimate)**.

| # | Change | Where | Effort | Measured benefit |
|---:|---|---|---|---|
| 1 | Brotli `Optimal` for dynamic responses | app | 2 lines | 32.5 → 3.5 KB HTML at 50 rows, about +10 ms server |
| 2 | Plain URL (or response compression) for `unpoly.min.js` when `@Assets` serves it raw | app; fix upstream in Unpoly.Blazor | 1 line | 179 → 51 KB |
| 3 | Remove `up-preload` where `autoCache` is off (Nexora admin) | app | minutes | one page render per hover saved |
| 4 | Ship the minified `ui.js`, generated at build, checked in CI | library | small | 69.3 → 30.9 KB Brotli, every page |
| 5 | `@Assets` for library JS and CSS instead of `?v=` | app | small | immutable caching; removes revalidation requests |
| 6 | Render dropdown content on demand, or document the per-row cost | library / app | medium | at 1000 rows: HTML −62%, `up.hello` 297 → 47 ms |
| 7 | List only used components in `@source` (or generate the list) | app | small, easy to break | 27.7 → 14.0 KB CSS |
| 8 | One delegated pre-check instead of ~74 selector scans | library `ui.js` | medium | scanning is about half of compiler time; the gain is **not measured** |
| 9 | Split `ui.js` into core plus lazy modules | library | large | at most the unexecuted part, about 75% of it on a simple page; the gain is **not measured** |

Item 4 caveat: minifying does not change behaviour in principle. One run of the browser tests
against `ui.min.js` on 2026-12-25 passed 145 of 148, the other three passing on rerun; it predates
later edits to `ui.js`, so run them again before switching.

## Performance budget for CI

Asset sizes are deterministic, so they can gate a build. Timings on shared runners are not, so
keep them out of the gate.

Save as `tools/perf-budget.mjs`, then run `node tools/perf-budget.mjs` from the repository root.
The script was run against the tree on 2026-12-25 and passed; the script itself is not committed.

```js
import { readFileSync } from 'node:fs'
import { brotliCompressSync, constants } from 'node:zlib'

const lib = 'src/Unpoly.Blazor.Shadcn/wwwroot/'
const budgets = {
  [lib + 'ui.js']: 75_000,                  // now 69 433
  [lib + 'ui.min.js']: 34_000,              // now 30 939
  [lib + 'ui.safari15.css']: 8_000,         // now  6 870
  [lib + 'toastify/toastify.js']: 3_700,    // now  3 221
  [lib + 'airdatepicker/air-datepicker.js']: 13_500,
  [lib + 'motion/motion.js']: 46_000,
  'demo/Unpoly.Blazor.Shadcn.Demo/wwwroot/app.css': 41_000,  // now 37 120
}

let failed = false
for (const [file, max] of Object.entries(budgets)) {
  // Normalise line endings so Windows and Linux checkouts report the same number.
  const text = readFileSync(file, 'utf8').replace(/\r\n/g, '\n')
  const size = brotliCompressSync(text, { params: { [constants.BROTLI_PARAM_QUALITY]: 11 } }).length
  const ok = size <= max
  failed ||= !ok
  console.log(`${ok ? 'ok  ' : 'FAIL'} ${size} / ${max}  ${file}`)
}
process.exit(failed ? 1 : 0)
```

Targets for an application page, to check by hand or in a nightly job **(proposed, not enforced)**:

| Metric | Budget |
|---|---|
| Compressed JS on first load | ≤ 140 KB |
| Compressed CSS | ≤ 40 KB |
| HTML, compressed | ≤ 30 KB |
| DOM elements | ≤ 3 000 |
| `up.render` of the main target, unthrottled | ≤ 150 ms |

## Limits of this measurement

- **The demo was not run.** The disk filled during its publish. Demo numbers are file sizes and
  code reading only.
- **Nexora was not run.** Its numbers are asset sizes and code reading; no page timing, no
  database.
- **No real device, real network, HTTPS, HTTP/2 or CDN.**
- **MAUI** (the `MutationObserver` driver) was not measured.
- **The source moved during the run.** `ui.js` and several components had uncommitted edits from
  other work by the end. File sizes in the first table are from the tree at the end of the run;
  browser timings used a copy taken at the start.
- One machine, one session, medians of 7–15 runs, no confidence intervals. The machine was not
  otherwise idle.
