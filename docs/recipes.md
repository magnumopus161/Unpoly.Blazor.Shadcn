# Recipes

Five use cases, each as complete Razor pages. For when to use this stack, see
[why-and-when.md](why-and-when.md).

**Checked on 2026-12-25:** the code below is copied verbatim from a temporary project
(`net10.0`, SDK 11.0.100, `Unpoly.Blazor` 0.1.0, library at commit `46e3d04`) that built with
0 errors and passed 14 Chromium checks. That project **did not load Tailwind**, so appearance was
not checked. For styling, follow "Wiring a head" in the [README](../README.md).

## Shared setup

`RecipesApp.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <!-- Unpoly owns navigation: NavigateTo() must redirect, not throw, on static SSR. -->
    <BlazorDisableThrowNavigationException>true</BlazorDisableThrowNavigationException>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Unpoly.Blazor" Version="0.1.0" />
    <!-- Point this at wherever the design system lives (a submodule in Nexora). -->
    <ProjectReference Include="../lib/Unpoly.Blazor.Shadcn/Unpoly.Blazor.Shadcn.csproj" />
  </ItemGroup>
</Project>
```

`Program.cs`

```csharp
using RecipesApp;
using RecipesApp.Components;
using Unpoly.Blazor;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();          // static SSR only: no interactive render modes
builder.Services.AddSingleton<ProductStore>();  // stands in for your repository
builder.Services.AddUnpoly(o => o.MainTargets = [".content"]);

var app = builder.Build();

app.UseUnpoly();        // before UseAntiforgery: sets Vary, empties 204/304 bodies
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>();

app.Run();
```

`ProductStore.cs` (in-memory; replace with a real repository)

```csharp
namespace RecipesApp;

public sealed record Product(Guid Id, string Name, string Category, decimal Price);

public sealed class ProductStore
{
    private readonly object _gate = new();
    private readonly List<Product> _items =
        [.. Enumerable.Range(1, 45).Select(i => new Product(
            Guid.NewGuid(), $"Product {i:00}", i % 2 == 0 ? "shoes" : "bags", 10 + i))];

    public IReadOnlyList<Product> All() { lock (_gate) return [.. _items]; }

    public Product? Find(Guid id) { lock (_gate) return _items.Find(p => p.Id == id); }

    public void Upsert(Product product)
    {
        lock (_gate)
        {
            var at = _items.FindIndex(p => p.Id == product.Id);
            if (at < 0) _items.Insert(0, product); else _items[at] = product;
        }
    }

    public void Remove(Guid id) { lock (_gate) _items.RemoveAll(p => p.Id == id); }
}
```

`Components/_Imports.razor`

```razor
@using Microsoft.AspNetCore.Components.Forms
@using Microsoft.AspNetCore.Components.Routing
@using Microsoft.AspNetCore.Components.Web
@using RecipesApp
@using RecipesApp.Components.Layout
@using Unpoly.Blazor
@using Unpoly.Blazor.Shadcn.Components
```

`Components/App.razor`

```razor
<!DOCTYPE html>
<html lang="en">
<head>
    <UpChrome>
        <meta charset="utf-8" />
        <meta name="viewport" content="width=device-width, initial-scale=1" />
        <base href="/" />
        @* Link your Tailwind output here; see the library README, "Wiring a head". *@
        <UnpolyHead />
        <script src="_content/Unpoly.Blazor.Shadcn/ui.js" defer></script>
    </UpChrome>
    <HeadOutlet />
</head>
<body>
    <Router AppAssembly="typeof(App).Assembly">
        <Found Context="routeData">
            <RouteView RouteData="routeData" DefaultLayout="typeof(MainLayout)" />
        </Found>
    </Router>
    @* No blazor.web.js: its enhanced navigation and Unpoly would fight over clicks and submits. *@
</body>
</html>
```

`Components/Layout/MainLayout.razor`

```razor
@inherits LayoutComponentBase

<UpChrome>
    <nav>
        <a href="/products">CRUD</a> · <a href="/shop">Shop</a> · <a href="/catalog">Overlay</a> ·
        <a href="/search">Search</a> · <a href="/upload">Upload</a>
    </nav>
</UpChrome>

<main class="content">@Body</main>
```

`<UnpolyHead />` is enough for a demo. An app with sign-in or CSP nonces should read "Costs
actually paid" in why-and-when.md first.

Three rules for every form:

- It has `@formname`, `<AntiforgeryToken />` and `method`.
- A validation failure returns **422**, so Unpoly uses `up-fail-target`.
- Success redirects (Post/Redirect/Get).

## 1. CRUD admin

One form for both create and edit; `?edit=<id>` is in the URL. Delete asks for confirmation
(`data-ask`, built by `ui.js`).

`Components/Pages/Products.razor`

```razor
@page "/products"
@inject ProductStore Store
@inject NavigationManager Nav

<PageTitle>Products</PageTitle>
<h1>Products</h1>

@* Success swaps the form and the list. A 422 swaps only the form (up-fail-target). *@
<form id="product-form" method="post" @onsubmit="Save" @formname="save-product"
      up-target="#product-form, [data-list]" up-fail-target="#product-form" up-disable>
    <AntiforgeryToken />
    <input type="hidden" name="Form.Id" value="@Form.Id" />
    <FormField For="name" Label="Name">
        <Input id="name" name="Form.Name" value="@Form.Name" />
    </FormField>
    <FormField For="price" Label="Price">
        <Input id="price" Type="number" name="Form.Price" value="@($"{Form.Price}")" />
    </FormField>
    <FormMessage Message="@Error" />
    <Button Type="submit">@(Form.Id is null ? "Add" : "Save")</Button>
</form>

<div data-list>
    <Table>
        <TableBody>
            @foreach (var p in Store.All().Take(10))
            {
                <TableRow @key="p.Id">
                    <TableCell>@p.Name</TableCell>
                    <TableCell>@p.Price</TableCell>
                    <TableCell>
                        <Button Href="@($"/products?edit={p.Id}")" Variant="ghost"
                                up-target="#product-form">Edit</Button>
                        <form method="post" @onsubmit="() => Delete(p.Id)" @formname="@($"delete-{p.Id}")"
                              up-target="[data-list]" up-disable>
                            <AntiforgeryToken />
                            <Button Type="submit" Variant="destructive"
                                    data-ask="@($"Delete {p.Name}?")">Delete</Button>
                        </form>
                    </TableCell>
                </TableRow>
            }
        </TableBody>
    </Table>
</div>

@code {
    public sealed class ProductForm
    {
        public Guid? Id { get; set; }
        public string? Name { get; set; }
        public decimal Price { get; set; }
    }

    [CascadingParameter] public HttpContext Ctx { get; set; } = default!;
    [SupplyParameterFromQuery(Name = "edit")] public Guid? EditId { get; set; }
    [SupplyParameterFromForm(Name = "Form", FormName = "save-product")] public ProductForm? Posted { get; set; }

    ProductForm Form = new();
    string? Error;

    protected override void OnParametersSet()
    {
        if (Posted is not null) Form = Posted;
        else if (EditId is { } id && Store.Find(id) is { } p)
            Form = new() { Id = p.Id, Name = p.Name, Price = p.Price };
    }

    void Save()
    {
        if (string.IsNullOrWhiteSpace(Form.Name) || Form.Price <= 0)
        {
            Ctx.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            Error = "Name is required and price must be above zero.";
            return;
        }

        var existing = Form.Id is { } id ? Store.Find(id) : null;
        Store.Upsert(existing is null
            ? new Product(Guid.NewGuid(), Form.Name.Trim(), "bags", Form.Price)
            : existing with { Name = Form.Name.Trim(), Price = Form.Price });
        Nav.NavigateTo("/products");   // Post/Redirect/Get
    }

    void Delete(Guid id)
    {
        Store.Remove(id);
        Nav.NavigateTo("/products");
    }
}
```

Notes:
- With JS off the forms still work, but **delete does not ask first**.
- The page has no authorization. A real app adds `[Authorize]` and checks permissions in the handlers.
- With two concurrent editors, the last save wins. Add a concurrency token if that matters.

## 2. Filters and pagination in the URL

`Components/Pages/Shop.razor`

```razor
@page "/shop"
@inject ProductStore Store
@inject NavigationManager Nav

<PageTitle>Shop</PageTitle>

@* A GET form: the filters ARE the URL, so Back, reload and sharing need no client state.
   The form is part of the target too, so "Clear" resets the controls. *@
<form method="get" action="/shop" id="filters" up-target="#filters, [data-list]" up-history="true"
      up-autosubmit up-watch-event="change">
    <Select name="category" aria-label="Category">
        <SelectItem Value="">All categories</SelectItem>
        <SelectItem Value="bags" Selected="@(Category == "bags")">Bags</SelectItem>
        <SelectItem Value="shoes" Selected="@(Category == "shoes")">Shoes</SelectItem>
    </Select>
    <Select name="sort" aria-label="Sort">
        <SelectItem Value="">Name</SelectItem>
        <SelectItem Value="price" Selected="@(Sort == "price")">Price</SelectItem>
    </Select>
    <noscript><Button Type="submit">Apply</Button></noscript>
    <Button Href="/shop" Variant="ghost" up-target="#filters, [data-list]" up-history="true">Clear</Button>
</form>

<div data-list>
    <p>@Total items · page @Current of @Pages</p>
    <ul>
        @foreach (var p in Items)
        {
            <li @key="p.Id">@p.Name (@p.Category) @p.Price</li>
        }
    </ul>
    <Pagination>
        <PaginationContent>
            @for (var i = 1; i <= Pages; i++)
            {
                var number = i;
                <PaginationItem>
                    <PaginationLink Href="@PageUrl(number)" IsActive="@(number == Current)"
                                    up-target="[data-list]" up-history="true">@number</PaginationLink>
                </PaginationItem>
            }
        </PaginationContent>
    </Pagination>
</div>

@code {
    const int PageSize = 10;

    [SupplyParameterFromQuery] public string? Category { get; set; }
    [SupplyParameterFromQuery] public string? Sort { get; set; }
    [SupplyParameterFromQuery] public int? Page { get; set; }

    IReadOnlyList<Product> Items = [];
    int Total, Pages = 1, Current = 1;

    protected override void OnParametersSet()
    {
        // In a real app, push Where/OrderBy/Skip/Take down to the database.
        var query = Store.All().Where(p => string.IsNullOrEmpty(Category) || p.Category == Category);
        query = Sort == "price" ? query.OrderBy(p => p.Price) : query.OrderBy(p => p.Name);
        var all = query.ToList();

        Total = all.Count;
        Pages = Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
        Current = Math.Clamp(Page ?? 1, 1, Pages);
        Items = [.. all.Skip((Current - 1) * PageSize).Take(PageSize)];
    }

    // Keeps the current filters and changes only the page.
    string PageUrl(int number) => Nav.GetUriWithQueryParameter("page", number == 1 ? null : (int?)number);
}
```

Notes:
- Changing a filter drops `page`, because a GET form submits only its own fields.
- With real data, filter and paginate in the database query; do not `ToList()` the whole table
  as the in-memory store does here.
- With many pages, collapse the numbers with an ellipsis; see `Pager` in Nexora's `src/Nexora.UI`.

## 3. Modal form in an overlay

The modal is not a component: it is a real route opened in a new layer. The server decides when
to close it, with `UpAcceptLayer`.

`Components/Pages/Catalog.razor`

```razor
@page "/catalog"
@inject ProductStore Store

<PageTitle>Catalog</PageTitle>

@* A real link to a real route. With up-layer it opens in a modal; without JavaScript it is a page.
   up-on-accepted runs in the opener when the server accepts the layer. *@
<Button Href="/catalog/new" up-layer="new modal" up-history="false"
        up-on-accepted="up.reload('[data-list]')">New product</Button>

<ul data-list>
    @foreach (var p in Store.All().Take(5))
    {
        <li @key="p.Id">@p.Name</li>
    }
</ul>
```

`Components/Pages/NewProduct.razor`

```razor
@page "/catalog/new"
@inject ProductStore Store
@inject NavigationManager Nav

<PageTitle>New product</PageTitle>
<h2>New product</h2>

<form id="new-product" method="post" @onsubmit="Save" @formname="new-product"
      up-target="#new-product" up-disable>
    <AntiforgeryToken />
    <FormField For="new-name" Label="Name">
        <Input id="new-name" name="Name" value="@Name" />
    </FormField>
    <FormMessage Message="@Error" />
    <Button Type="submit">Create</Button>
</form>

@code {
    [CascadingParameter] public HttpContext Ctx { get; set; } = default!;
    [SupplyParameterFromForm(Name = "Name", FormName = "new-product")] public string? Name { get; set; }

    string? Error;

    void Save()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            Ctx.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            Error = "Name is required.";
            return;
        }

        var product = new Product(Guid.NewGuid(), Name.Trim(), "bags", 1);
        Store.Upsert(product);

        // In an overlay: close it and hand the id to the opener. As a plain page: redirect.
        if (Ctx.IsUpOverlay()) Ctx.UpAcceptLayer(new { id = product.Id });
        else Nav.NavigateTo("/catalog");
    }
}
```

Notes:
- If the content is already on the page, use `<Dialog>`; if it comes from the server, use an overlay.
- `up-on-accepted` is JavaScript in an attribute. If CSP blocks inline script, configure Unpoly's
  nonce handling, or subscribe to the event in a `.js` file.
- An overlay is not a security boundary: `/catalog/new` can be opened directly, so protect the route.

## 4. Live search

`Components/Pages/Search.razor`

```razor
@page "/search"
@inject ProductStore Store

<PageTitle>Search</PageTitle>

@* The input stays outside the target, so focus and caret survive every swap. *@
<form method="get" action="/search" role="search" up-target="#results" up-history="true"
      up-autosubmit up-watch-event="input" up-watch-delay="300">
    <Input Type="search" name="q" value="@Q" aria-label="Search products" autocomplete="off" />
</form>

<div id="results" aria-live="polite">
    @if (string.IsNullOrWhiteSpace(Q))
    {
        <p>Type to search.</p>
    }
    else
    {
        <p>@Hits.Count results for “@Q”</p>
        <ul>
            @foreach (var p in Hits)
            {
                <li @key="p.Id">@p.Name</li>
            }
        </ul>
    }
</div>

@code {
    [SupplyParameterFromQuery] public string? Q { get; set; }

    IReadOnlyList<Product> Hits = [];

    protected override void OnParametersSet() =>
        Hits = string.IsNullOrWhiteSpace(Q)
            ? []
            : [.. Store.All().Where(p => p.Name.Contains(Q.Trim(), StringComparison.OrdinalIgnoreCase)).Take(20)];
}
```

Notes:
- `up-watch-delay` is the debounce. Every pause in typing is one request and one query.
- By default Unpoly aborts an earlier request that targets the same fragment.
- With a distant database, require a minimum term length and add an index. `Contains` on a large
  table is very slow.
- This recipe is not enough for combobox-style suggestions (arrow keys, picking an item).

## 5. Upload

`Components/Pages/Upload.razor`

```razor
@page "/upload"
@inject IWebHostEnvironment Env

<PageTitle>Upload</PageTitle>

@* SubmitWithForm: the file travels with the form, and Unpoly sends it as FormData.
   Without JavaScript the same markup is an ordinary multipart post. *@
<form id="upload-form" method="post" enctype="multipart/form-data" @onsubmit="Save" @formname="upload"
      up-target="#upload-form" up-disable>
    <AntiforgeryToken />
    <FileUpload Name="Photo" Action="" SubmitWithForm="true" Required="true"
                Accept="image/png,image/jpeg" MaxBytes="@MaxBytes"
                Hint="PNG or JPEG, up to 2 MB" />
    <FormMessage Message="@Error" />
    @if (Saved is not null)
    {
        <p role="status">Saved as @Saved</p>
    }
    <Button Type="submit">Upload</Button>
</form>

@code {
    const int MaxBytes = 2 * 1024 * 1024;

    [CascadingParameter] public HttpContext Ctx { get; set; } = default!;
    [SupplyParameterFromForm(Name = "Photo", FormName = "upload")] public IFormFile? Photo { get; set; }

    string? Error, Saved;

    async Task Save()
    {
        // Accept and MaxBytes above are only hints to the browser. Check again here.
        if (Photo is null || Photo.Length == 0) { Fail("Choose a file."); return; }
        if (Photo.Length > MaxBytes) { Fail("File is larger than 2 MB."); return; }

        using var buffer = new MemoryStream();
        await Photo.CopyToAsync(buffer);
        var bytes = buffer.ToArray();

        // Check the leading bytes; the client's file name and content type prove nothing.
        var extension =
            bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47]) ? ".png" :
            bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? ".jpg" : null;
        if (extension is null) { Fail("Only PNG or JPEG."); return; }

        // Outside wwwroot: nothing uploaded is served until you decide to serve it.
        var directory = Path.Combine(Env.ContentRootPath, "uploads");
        Directory.CreateDirectory(directory);
        Saved = $"{Guid.NewGuid():N}{extension}";
        await File.WriteAllBytesAsync(Path.Combine(directory, Saved), bytes);
    }

    void Fail(string message)
    {
        Ctx.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
        Error = message;
    }
}
```

Notes:
- Files go to `uploads/`, outside `wwwroot`. To show them, write an endpoint that checks
  permissions, or push them to object storage.
- Checking the first few bytes does **not** prove an image is safe. Decode and re-encode images
  you serve publicly.
- Set a request size limit on the server and the proxy; the code above checks only after receiving.
- There is no progress bar: Unpoly's documentation lists no upload progress event. For large
  files, upload directly to storage with your own JS.
- A 422 re-renders the form, so the user has to pick the file again. To keep an image across
  validation errors, use `<FileUpload>` in its default mode: point `Action` at an endpoint that
  returns `{ "url": "…" }`, and the form posts only the URL. That endpoint must do its own
  authentication, antiforgery and file checks.

## Check it yourself

Create a project from "Shared setup", copy the pages, then:

```bash
dotnet run
```

Open `/products`, `/shop`, `/catalog`, `/search` and `/upload`. In the Network tab, Unpoly
requests carry an `X-Up-Version` header.
