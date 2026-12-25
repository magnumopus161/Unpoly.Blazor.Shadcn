# Roadmap: making Unpoly.Blazor + Shadcn a better choice than React + shadcn

Scope: **static SSR, .NET teams**. It does not aim to beat React for apps heavy in client-side state.
Status: proposal, not implemented. Surveyed 2026-12-25 on submodule `46e3d04`,
`Unpoly.Blazor` 0.1.0 and the Nexora app (working tree, with uncommitted changes).

Paths starting with `src/` in sections 2 and 4 belong to **Nexora**, not to this repository.

## Positioning

What React + shadcn does not give you out of the box and this stack does: validate once in C#, no
API layer, state in the URL, forms that work with JS off. The roadmap concentrates on the places
where that promise **currently has to be hand-written**, not on more decorative components.

Effort: **S** = one component or compiler with tests; **M** = several components, a server part,
demos in both heads; **L** = an architectural change or a new package with a large API surface.

## 1. What exists

| Group | Current state |
|---|---|
| Components | Nearly the full shadcn set, plus "Beyond shadcn" (FileUpload, TagsInput, QuantityInput, DatePicker, Stepper, media, motion, pricing) |
| Extra packages | `.ECharts`, `.Maps` |
| JS | `ui.js`, 5,900 lines (300 KB, minified 119 KB), one file for every component |
| Server API | In the `Unpoly.Blazor` repository: `AddUnpoly`, `<UnpolyHead>`, `<UpChrome>`, `<UpLayout>`, `UpRequest`/`UpResponse` (`UpEmit`, `UpValidatingFields`, layers, cache) |
| Toast, confirm | `toast()`, `Ctx.UpEmit("sonner:toast", …)`, `[data-ask]`, `window.shadcnUi` for Vietnamese text |
| Tooling | Class/variant/API/icon/theme generators with `--check` in CI; parity tests against upstream; Safari 15 and Tailwind 3 compat sets |
| Tests | 267 `[Fact]`/`[Theory]` (unit and in-browser behaviour) |
| Docs | Web + MAUI demos, `SKILL.md`, `API.md`, `BLOCKS.md` |
| Template | `dotnet new unpoly-blazor` (on NuGet: `Unpoly.Blazor.Templates` 0.1.0), **Shadcn not wired in** |
| NuGet | `Unpoly.Blazor` 0.1.0 is published. `Unpoly.Blazor.Shadcn` is **not** (the csproj already has a `PackageId`) |

## 2. Real pain in Nexora

### 2.1 Notifications after a redirect

- `Ctx.UpEmit` does not survive a 302: `fetch` follows the redirect and sees only the final response's headers.
- So toast text moved to the client: 51 `data-flash-success` attributes in Admin, plus a reader
  built on a `WeakMap` and `up:request:loaded` (`src/Nexora.Admin/wwwroot/js/app.js:873-925`).
  The server cannot choose the text from the actual result.
- The storefront works around it with a `?added=true` query
  (`src/Nexora/Components/Pages/ProductPage.razor:415,442-445,689`).
- Layouts contain an empty `<div up-flashes></div>` that nothing renders into
  (`src/Nexora.Admin/Components/Layout/MainLayout.razor:244`,
  `src/Nexora/Components/Layout/MainLayout.razor:27`).

### 2.2 Forms and validation

- 162 `<form>` tags, **0** `EditForm`, DataAnnotations barely used.
- 163 places set 422 by hand. Each form collapses its errors into one `Error` string, so the user
  cannot tell which field is wrong
  (`src/Nexora.Admin/Components/Pages/ProductEdit.razor`, method `Save`).
- Money has to be re-read from `Request.Form` because the binder reads `60.000` as 60
  (`ProductEdit.razor`, `ReadRawMoneyFromRequest`).

### 2.3 Data tables

Every list page assembles its own: `Shared/SortHeader.razor`, `src/Nexora.UI/Components/Pager.razor`,
a debounced filter form that keeps the caret (`app.js:98-130`), bulk selection
(`app.js:1107-1146`), and an exception list of "what does not show a skeleton" (`app.js:58`). The
`up-target`, `up-history`, `up-fallback` trio repeats on every form and "Clear filters" button.

### 2.4 Hand-written JS, duplicated across heads

| Job | Location | Copies |
|---|---|---|
| Close the Sheet on navigation | `app.js:851` (Admin) | 5 heads |
| Show/hide password | `app.js:1149` | 5 heads |
| `data-money` input | `app.js:950` | 5 heads |
| Pick a skeleton by route | `app.js:60-94` | at least 3 heads |
| Upload: reload gallery, draft images, paste URL | `app.js:661-834` | Admin |
| Drag to reorder | `app.js:1198-1318` | Admin, used on 3 pages |
| Sync tab to the URL | `app.js:1321` | Admin |
| Rich text editor (`execCommand`, sanitizer) | `app.js:156-653` | Admin |

Keep in Nexora and do not move to the library: collection sale pricing (`app.js:985`), VietQR
preview (`app.js:1339`). Those are business logic.

### 2.5 Available but unused, or duplicated

- `src/Nexora/wwwroot/js/app.js:200-257` has a `[data-qty]` compiler that returns immediately for
  `QuantityInput`. Both `data-qty` sites in this head are `QuantityInput`, so the branch that
  blocks presses while the cart is busy (`cartBodyBusy`) **no longer runs**. The TradingCards head
  has the same pattern. Check in a browser whether pressing quickly in the cart misbehaves.
- `src/Nexora.Storefront.Modern/Components/Pages/ProductPage.razor:168` builds its own quantity
  control from `InputGroup` although `QuantityInput` exists.
- Showing/hiding the variant table (`app.js:932`) is a job for `up-switch`; the filter debounce
  could be `up-autosubmit` + `up-watch-delay`. This is a **documentation** bug: users do not know
  Unpoly already does it.

## 3. Against the React ecosystem

| Topic | React + shadcn | Unpoly already has | Missing | Approach |
|---|---|---|---|---|
| Forms + validation | React Hook Form / TanStack Form | `up-validate`, 422 re-render, request batching | Link to `EditContext`, per-field errors | **Wrap** |
| Data table | A guide to assembling one with TanStack Table, not a ready component | follow, history, autosubmit | State from URL, sort, row selection | **Component** |
| Optimistic UI | `useOptimistic`, React Query | `up.preview`, `[up-preview]`, `up.template` | Sample recipes | **Guide** |
| Server toasts | Wire it yourself | `up-flashes`, `X-Up-Events` | Survive a redirect | **Wrap** |
| Infinite scroll | Third-party library | `up-defer="reveal"`, `up-intersect-margin` | Sample block | **Guide** |
| File upload | Third-party library | progress bar | Multiple files, gallery, paste URL | **Extend** `FileUpload` |
| i18n | react-intl, i18next | no | Components' default text | **Wrap** `IStringLocalizer` |
| `new` template | `create-next-app`, `shadcn init` | no | A template with Shadcn wired in | **Build** |
| Adding components | `shadcn add` and registries | no | NuGet | **NuGet**, no CLI yet |

Cautions when using what already exists:

- A cached page can replay an old flash; `up-flashes` does not hide itself.
- Optimistic rendering duplicates view logic on the client; Unpoly's docs advise it only when very
  little is repeated.
- `up-defer` style infinite scroll does not put loaded pages in the URL: going back lands on page 1.

## 4. Proposals

The library currently keeps the rule "components do not know Unpoly exists". A, B and D need both
sides, so they go in a **bridge package**, `Unpoly.Blazor.Shadcn.Forms` (working name), that
references both, the same way `.ECharts` is split out. The core stays as it is.

### A. Flash and toast that survive a redirect

**Problem:** section 2.1. **Who needs it:** every POST → redirect → GET app.

```csharp
Ctx.Flash().Success("Changes saved");
Nav.NavigateTo($"/products/{id}");
```

```razor
@* layout, once *@
<Toaster />
```

`Flash()` writes a cookie encrypted with Data Protection; `<Toaster>` reads it, deletes it and
renders into the `[up-flashes]` region; a compiler in `ui.js` turns each element into `toast()`.
Requests without a redirect (200, 422) use the same API and render directly. The text is still
visible with JS off.

**Effort:** S. **Risks:** Unpoly's cache replays a toast (needs a nonce to deduplicate); the cookie
must be deleted before the response starts (mind streaming rendering); cookies are limited to 4 KB.

### B. Forms wired to `EditContext`

**Problem:** section 2.2. **Who needs it:** every form with more than one field.

```razor
<UpForm Model="Form" FormName="product" OnValidSubmit="Save" Target=".content">
    <UpField For="() => Form.Name" Label="Product name">
        <Input @attributes="context.Attributes" />
    </UpField>
    <UpField For="() => Form.BasePrice" Label="Base price">
        <MoneyInput @attributes="context.Attributes" />
    </UpField>
    <Button Type="submit">Save</Button>
</UpForm>

@code {
    async Task Save(FormOutcome outcome)
    {
        if (await Slugs.TakenAsync(Form.Handle))
        {
            outcome.Fail(() => Form.Handle, "Handle already exists");   // 422 + error on the right field
            return;
        }
    }
}
```

`UpForm` handles: server-side DataAnnotations; setting 422; validating only, without calling
`Save`, when `X-Up-Validate` is present; antiforgery. `context.Attributes` carries `name`, `id`,
`value`, `aria-invalid`, `aria-describedby`, `up-validate`. Ships with `MoneyInput`, whose value
type parses `60.000` and `60,000` on the server (**test first** whether Blazor's form mapper
accepts an `IParsable<T>` type like that).

**Do not write client-side validation.** ASP.NET has an approved API for client validation in
static SSR for .NET 11 ([dotnet/aspnetcore#67800](https://github.com/dotnet/aspnetcore/issues/67800));
its release status has not been checked. Build `UpForm` on `EditForm` to get it for free.

**Effort:** M. **Risks:** nested and list field names (`Form.Variants[0].Sku`) must match the form
mapper; `up-validate` sends many requests to a distant database, so by default enable it per field;
.NET 11 client validation and `up-validate` may step on each other.

### C. NuGet, `<ShadcnHead>`, template

**Problem:** it cannot be installed with `dotnet add package`. Wiring today is 8 script/css tags in
the right order, plus `@source` for `ui.js` (forget it and production breaks silently). Nexora
invented its own cache busting (`Stamp`) and applies it inconsistently:
`src/Nexora/Components/App.razor:19-20` has none. **Who needs it:** newcomers; this is the first
barrier compared with `shadcn init`.

```razor
<UnpolyHead />
<ShadcnHead Safari15="true" />   @* right order, version in the URL, .min in Production *@
```

```bash
dotnet new install Unpoly.Blazor.Shadcn.Templates
dotnet new unpoly-shadcn -o Shop   # Tailwind pre-built, layout, login, one sample CRUD
```

**Effort:** M. **Risks:** the app's Tailwind must scan `.razor` files inside a NuGet package
(versioned path): needs an MSBuild target that copies the class sources to `obj/`, or a published
class list. This is the hardest part, so try it first. Once published, SemVer has to be honoured;
the README says "copy-in source, not a package", so the position needs deciding. Licences of
vendored assets must ship with the package.

### D. URL-driven DataTable

**Problem:** section 2.3. **Who needs it:** every admin page.

```razor
<DataTable TRow="ProductRow" Id="products" Result="Page" Query="Query" Key="r => r.Id">
    <Toolbar><Input type="search" name="q" value="@Query.Search" /></Toolbar>
    <Columns>
        <Column Title="Name" Sort="name">@context.Name</Column>
        <Column Title="Price" Sort="price" Numeric>@context.Price</Column>
    </Columns>
    <BulkActions><Button Type="submit" name="action" value="hide">Hide selected</Button></BulkActions>
    <Empty>No products.</Empty>
</DataTable>

@code {
    [SupplyParameterFromQuery] ... // TableQuery: Page, Sort, Dir, Search
}
```

The app still writes the query; the component handles only URLs, sort headers, the pager, row
selection and swapping the right region. No client-side filtering or sorting.

**Effort:** L. **Risk:** the column API grows into a rewrite of TanStack. Limits: no resizing, no
column pinning, no virtualization. Port Nexora's Products page as a trial before fixing the API.

### E. Move compilers proven in Nexora into the library

**Problem:** section 2.4. **Who needs it:** Nexora immediately, and every similar app.

```razor
<Sheet CloseOnNavigate="true">          @* perhaps should be the default *@
<PasswordInput name="password" />
<Tabs SyncQuery="tab">
<TableBody data-bulk-scope> … </TableBody>
<SortableList Name="OrderedIds"> … </SortableList>
<SkeletonFor Path="/products"> … </SkeletonFor>
```

**Effort:** S each, `SortableList` M (needs keyboard reordering).
**Risk:** each one makes `ui.js` bigger; repository rules require updating both demos.

### F. `FileUpload` for galleries

**Problem:** Nexora writes about 170 lines around `FileUpload` to reload the gallery after an
upload, collect draft images and accept pasted URLs.

```razor
<FileUpload Name="Form.ImageUrls" Action="/products/images" Multiple AllowUrl
            RefreshTarget="[data-product-images]" />
```

**Effort:** M. **Risk:** changes the existing JSON contract and `file-uploaded` event. Leave file
signature, size and antiforgery checks on the server to the app, and only document them
(`src/Nexora.Admin/AdminEndpoints.cs` is an example).

### G. i18n

**Problem:** default text is English, so apps pass each parameter again and declare
`window.shadcnUi` in JS (`app.js:3-20`).

```csharp
builder.Services.AddShadcn(o => o.UseStrings(ShadcnStrings.Vietnamese));
```

One source for both C# parameters and `window.shadcnUi` (printed by `<ShadcnHead>`). Allow
plugging in `IStringLocalizer`. **Effort:** M. **Risk:** every default string must be reviewed;
multi-tenant apps need per-request resolution, not static state.

### H. Recipes instead of code

Add to `BLOCKS.md` and the demo: optimistic toggle and cart badge (`up.preview`), infinite scroll
(`up-defer="reveal"`), filter debounce (`up-autosubmit` + `up-watch-delay`), show/hide fields
(`up-switch`), edit in an overlay (`up-layer="new"` + `UpAcceptLayer`).
**Effort:** S. **Risk:** recipes go stale when Unpoly changes; each needs a behaviour test.

### I. Rich text editor (later)

`app.js:156-653` is nearly 500 lines on the deprecated `execCommand`. If done: a separate package
wrapping a maintained editor, with server-side sanitizing. **Effort:** L. **Risk:** HTML security
and maintenance burden. Only when a second app needs it.

## 5. Not worth doing

- **React-style client state** (controlled props, `asChild`, a store). Already settled as untranslatable.
- **A JavaScript validation engine of our own.** .NET 11 is doing it.
- **C# wrappers for every `up-*`** (`UpTarget=`, `UpPoll=`). Attribute splatting is enough, and
  Unpoly's docs apply verbatim.
- **Our own optimistic UI framework.** `up.preview` exists.
- **A shadcn-style `add` CLI for now.** `ui.js` is one block and components cannot be separated;
  NuGet goes first. Revisit when someone needs to edit markup without forking.
- **Interactive (Server/WASM) islands inside library components.** Breaks static SSR.
- **More decorative components** (pricing, dock, aurora) before A–D are done.
- **Chasing TanStack Table** (virtualization, column pinning and resizing).

## 6. Priorities

| # | Item | Value | Effort | Notes |
|---|---|---|---|---|
| 1 | **A. Flash across redirects** | High | S | Removes about 50 lines of JS and 51 attributes in Admin |
| 2 | **B. UpForm / UpField** | Very high | M | The strongest reason to choose this stack |
| 3 | **C. NuGet + ShadcnHead + template** | Very high for newcomers | M | If it cannot be installed, nobody sees A and B |
| 4 | E. Compilers from Nexora | High | S each | Can be interleaved; Sheet and PasswordInput first |
| 5 | D. DataTable | High | L | After B and the row selection part of E |
| 6 | H. Recipes | Medium | S | |
| 7 | F, G | Medium | M | |
| 8 | I. Rich text | Low | L | Wait for demand |

**First three:** A, B, C.

A is small and lays the groundwork for the bridge package. B reuses A to report results. C gets
both to people outside Nexora; the "Tailwind scans classes from a NuGet package" experiment
should come at the very start of C, because it decides whether C is feasible this way.

After each item, port one real Nexora page and count the lines removed. If nothing can be removed,
the API is not right yet.

## Sources

- Unpoly: [flashes](https://unpoly.com/flashes), [validation](https://unpoly.com/validation),
  [optimistic rendering](https://unpoly.com/optimistic-rendering),
  [infinite scrolling](https://unpoly.com/infinite-scrolling),
  [watch options](https://unpoly.com/watch-options)
- ASP.NET: [client validation for static SSR](https://github.com/dotnet/aspnetcore/issues/67800)
- shadcn: [data table](https://ui.shadcn.com/docs/components/data-table),
  [forms](https://ui.shadcn.com/docs/forms), [registry](https://ui.shadcn.com/docs/registry/namespace)
