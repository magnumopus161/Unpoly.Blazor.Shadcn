# React is very capable. Why use Unpoly.Blazor + Unpoly.Blazor.Shadcn?

Written 2026-12-25. Sample code is in [recipes.md](recipes.md).

## Short answer

Not because it is more capable than React. React can do everything this stack does, and much
more in the browser.

Choose this stack when all three of these are true **at the same time**:

1. The real state lives on the server. Screens are mostly lists, forms, filters and detail views.
2. The team writes C#/.NET and does not want to own a separate frontend tier (a JSON API,
   duplicated types, a client cache, a Node build and deployment).
3. Waiting one round trip per action is acceptable.

If any one is false, choose something else.

## What the stack is

| Layer | What it does |
|---|---|
| Blazor static SSR | Razor renders HTML once per request. No client event handlers, no circuit, no WebAssembly. [Docs](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes) |
| [Unpoly](https://unpoly.com) | One JavaScript file. Links and forms call the server, take the targeted HTML fragment (`up-target`) and swap it into the page. Includes overlays, history, server-side validation, polling and optimistic previews. |
| [Unpoly.Blazor](https://github.com/chicuong2k3/Unpoly.Blazor) | Server-side adapter: reads and writes the `X-Up-*` headers, and `<UpChrome>` skips the page shell when only a fragment is wanted. |
| Unpoly.Blazor.Shadcn | A port of shadcn/ui to Razor. What Radix does in React is done here by native elements (`<dialog>`, `<details>`, `[popover]`) or by `ui.js`. |

### Maturity, plainly

- **Unpoly**: MIT, no dependencies, current release 3.15.0 ([install](https://unpoly.com/learn/install)).
  Its community is far smaller than React's.
- **Unpoly.Blazor**: version 0.1.0, 0 stars on GitHub, no community beyond the author. Package
  0.1.0 bundles Unpoly **3.14.3**, one release behind upstream. The link
  `chicuong2k3/Unpoly.Blazor` currently redirects to `magnumopus161/Unpoly.Blazor`.
- **Unpoly.Blazor.Shadcn**: started 2026-08-28, less than four months old. It is source you copy
  or add as a submodule, not a NuGet package with a compatibility promise.

Using this stack means accepting that you may have to fix the last two libraries yourself.

## Comparison

| | Unpoly + Blazor SSR + Shadcn | Next.js/React + shadcn | Blazor Server | Blazor WASM | Blazor Auto | htmx + any server |
|---|---|---|---|---|---|---|
| UI state | URL and server HTML | Client, plus Server Components | In a circuit on the server | Client (.NET) | Both | URL and server HTML |
| Instant interaction (no network wait) | Only hand-written JS or native elements | Strongest | No, every event is a network trip | Yes | Yes, once the bundle is downloaded | Only hand-written JS |
| Offline | No | Possible, you design it | No | Possible (PWA) | Complicated | No |
| Works with JS off | Links and forms, if written correctly | Partly (Server Actions forms) | Prerender only | Prerender only | Prerender only | Possible, if written correctly |
| Server cost | One request per action, no held state | Depends on rendering mode | Memory per open circuit | Low for UI | Both | One request per action |
| Language | C# + some JS | TypeScript | C# | C# | C# | Server language + JS |
| Ecosystem | Very small | Very large | Large (.NET) | Large (.NET) | Large (.NET) | Medium |

### Against React/Next.js + shadcn

**React is stronger at:**
- Dense, interdependent interaction: state on the client, instant updates.
- `useOptimistic` and data/cache libraries ([docs](https://react.dev/reference/react/useOptimistic)).
- **Original** shadcn: new components are available immediately. The Blazor version has to be
  ported, and lacks `asChild`, `SelectTrigger`/`SelectContent` and `TooltipProvider` (see README).
- Third-party libraries (editors, data grids, drag and drop, charts) and hiring.

**Next.js has narrowed the gap:** Server Components do not ship their code to the browser,
Server Functions change data without a hand-written API, and forms can submit before JavaScript
loads ([docs](https://nextjs.org/docs/app/getting-started/mutating-data)). "No API to write" is
no longer an advantage unique to this stack.

**What React/Next costs** a .NET team: another language, a Node runtime, a server/client boundary
to manage (`'use client'`, serializable props), and, if the backend stays .NET, an API between
the two.

**What this stack costs:** anything beyond "submit a form, swap some HTML" is written as plain
`up.compiler` code, with no client component model. Nexora has about **3,150 lines of
hand-written JS** across five `app.js` files, 1,393 of them in the admin. This is not a
"no JavaScript" stack.

### Against Blazor Server, WASM and Auto

- **Blazor Server** gives real interactivity in C#, a small download and direct database access.
  In exchange every event is a network trip, every tab holds a circuit, a lost connection stops
  interactivity, and there is no offline support
  ([hosting models](https://learn.microsoft.com/en-us/aspnet/core/blazor/hosting-models)).
- **WASM** interacts without the network and can be a PWA. In exchange the first visit downloads
  the .NET runtime (larger and slower to load) and you need an API.
- **Auto** runs Server first and WASM afterwards. It has both sets of advantages and both sets
  of complexity: code has to work in two places.

They beat this stack in one way: components hold state and handle events in C#, without JS.
This stack wins in another: no circuit, no runtime download, and URLs and HTTP behave like the
ordinary web.

It need not be either/or: Blazor can turn on an interactive render mode for part of an app.
But Unpoly replaces DOM, while Blazor needs `blazor.web.js` and owns its DOM. **We have not tried
combining them**, so do not assume it works.

### Against htmx

Same hypermedia philosophy, so the strengths and limits are nearly the same.

- htmx is **smaller** (about 16 KB gzipped according to its [home page](https://htmx.org/),
  against 59.7 KB for Unpoly 3.15.0), more popular, works with any server, and supports
  WebSockets and Server-Sent Events.
- Unpoly **includes more**: stacked overlays that return a result to the page that opened them,
  history, fail targets by status, server-side validation. With htmx you assemble most of that.
- Unpoly has no built-in WebSocket/SSE support; periodic refresh is `up-poll`.

If you only need fragment swapping and want the larger community, choose htmx. If the app has
many modals and multi-step forms, Unpoly should save work. This document has no measurement to
prove that last sentence.

htmx's essay [When to use hypermedia](https://htmx.org/essays/when-to-use-hypermedia/) applies
here almost unchanged: a good fit when the UI is mostly text, images and CRUD and needs deep
links; a poor fit with many dynamic interdependencies, offline needs, or very frequently
changing state.

## Decision table

| Use case | Use it? | Why |
|---|---|---|
| Back-office CRUD (products, orders, coupons) | **Yes** | Forms and tables; the server is the source of truth. Nexora's admin works this way. |
| Storefront: catalogue, filters, pagination, cart | **Yes** | HTML from the server, filters are the URL, indexable by default. |
| Content pages, blog, landing page, customer portal | **Yes** | Almost no client state. |
| Internal tools for a .NET team | **Yes** | Few people, few layers. |
| Dashboard refreshed every few tens of seconds | **Fine** | `up-poll`. That is not realtime. |
| Multi-step wizard | **Fine** | One URL per step; drafts must be saved on the server. |
| Simple drag-to-reorder | **Fine, at a price** | You write the compiler and post the order back in a form. |
| Autocomplete, complex price calculator | **Think twice** | One request per keystroke, or the logic rewritten in JS. |
| Slow network or users far from the server | **Think twice** | Every action pays the full latency. |
| Chat, live prices, multi-user collaboration | **No** | No built-in push. Polling is not a substitute. |
| Complex editor (Figma, Docs, video timeline) | **No** | State is mostly client-side. The library has some media components, but they do not make this an editor platform. |
| Offline-first, PWA used in the field | **No** | Every change needs the server. |
| Game, interactive canvas, heavy map manipulation | **No** | Embed a JS widget; do not build the whole app this way. |
| Team already strong in React, backend not .NET | **No** | Every reason to choose it is gone. |
| Need for long-term support and easy hiring | **No** (for now) | 0.x libraries, one author. |

An app with one screen in the "No" group can still use this stack for the rest, and build that
screen as a separate page with a suitable tool.

## Proven versus assumed

### Proven (you can check it)

| Claim | Evidence |
|---|---|
| It runs a multi-shop commerce app: an admin and four storefronts, with no interactive render mode | Nexora's `src/`: about 87 files with `@page`, no `AddInteractive*` or `@rendermode` |
| CRUD, filters in the URL, overlay, live search and upload behave as described | Seven pages in recipes.md built with 0 errors; 14 Chromium checks passed on 2026-12-25 |
| The CRUD form and the filters still submit with JS off | Two of those 14 checks. **Only** those two flows, not every component |
| Component classes match shadcn except for declared differences | Parity tests and `deviations.json` |
| No circuit, no .NET runtime download | Configuration: only `AddRazorComponents()` |

### Measured, and less flattering than expected

gzip -9, measured on files in the repository on 2026-12-25:

| File | gzip |
|---|---|
| `unpoly.min.js` (3.14.3) | 58.8 KB |
| `ui.js` (what Nexora's admin loads) | 83.5 KB |
| `ui.min.js` | 35.4 KB |
| Nexora admin `app.js` | 15.7 KB |

The admin downloads about **158 KB of compressed JavaScript**, not counting Toastify, QR, the
date picker or charts. Do not advertise this stack as "almost no JavaScript".

`ui.min.js` is much smaller, but **nothing regenerates it automatically**, so it falls behind
`ui.js` whenever `ui.js` changes. Regenerate it after editing `ui.js`:

```bash
npx esbuild@0.25.12 src/Unpoly.Blazor.Shadcn/wwwroot/ui.js --minify --outfile=src/Unpoly.Blazor.Shadcn/wwwroot/ui.min.js
```

### Assumed, not measured

- "Faster than React." No benchmark compares the two on the same app.
- "Smaller bundle than React/Next." No equivalent Next app was measured.
- "Faster to write, less code, fewer bugs." Plausible with one API layer fewer, but there is no data.
- "Scales better than Blazor Server." Structurally true (no held circuit), not load tested.
- "Better SEO." HTML is there, that is true; ranking was not measured, and Next SSR also returns HTML.
- "AI agents write better code thanks to the bundled skill." Not evaluated.
- "Runs on Safari 15." There are shims, but the README says real Safari 15 was **not run**.

Nexora's speed-up (dashboard from 2000 ms to 161 ms) came from batching database queries, **not**
from the UI stack.

## Costs actually paid

Problems Nexora and the library have hit. You will hit them again if you do not know about them.

- **Stale antiforgery token after sign-in or sign-out.** `<UnpolyHead />` 0.1.0 writes the token
  into `<head>` once, and `<head>` does not re-run when `body` is swapped. Nexora drops
  `<UnpolyHead />` and generates its own script that reads the token from the current form
  (`HardeningExtensions.BuildUnpolyInitScript`).
- **CSP with nonces.** `<UnpolyHead />` emits an inline script without a nonce. A second reason
  to write your own.
- **`<UpChrome>` needs `Provides`.** Targeting an element inside a stripped shell swaps nothing.
- **`[up-disable]` also disables the hidden `_handler` and token fields.** If a 422 response does
  not re-render that form, the second submit returns 400.
- **Colliding script names.** `ui.js` must stay wrapped in an IIFE, or one duplicate `const`
  kills the whole file.
- **Forgetting `@source "ui.js"` in Tailwind** leaves select, dropdown and confirm dialog unstyled.
- **Caching of the library's static files.** Nexora appends its own per-build `?v=`.
- **Vulnerable dependency.** Building the library warns about `Microsoft.Extensions.Validation`
  10.0.11 (GHSA-rqwp-67g9-2w53). Nexora pins 10.0.16 in `Directory.Build.props`; other projects
  must do that themselves.

## Before you choose

1. Prototype your **hardest** screen, not a CRUD page.
2. Measure real latency from your users to your server.
3. List the widgets you need that the library does not have.
4. Agree on who fixes bugs in the two libraries.
