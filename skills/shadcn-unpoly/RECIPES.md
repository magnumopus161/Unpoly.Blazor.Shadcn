# Recipes

Right and wrong for the common tasks. Static SSR web head unless it says otherwise.

## Contents
Head wiring · Forms · Binding · Overlays · Fragment updates · Compilers · Theming · Class and attributes

## Head wiring

Inside `<head>`. `ui.js` decides **once, when it runs**, whether Unpoly exists, so it must run
after `<UnpolyHead />` (keep it `defer`).

```razor
<head>
    <link rel="stylesheet" href="app.css" />
    <link rel="stylesheet" href="_content/Unpoly.Blazor.Shadcn/toastify/toastify.css" />
    <UnpolyHead />
    <script src="_content/Unpoly.Blazor.Shadcn/toastify/toastify.js" defer></script>
    <script src="_content/Unpoly.Blazor.Shadcn/ui.js" defer></script>
    <HeadOutlet />
</head>
```

Keep these outside `<UpChrome>` (see the `unpoly-blazor` skill).

`DatePicker` also needs `airdatepicker/air-datepicker.{js,css}`. Safari 15 needs the `compat/`
scripts before Unpoly (see the library README).

Tailwind must **see** the library's classes, or components render unstyled:

```css
/* Tailwind 4 */
@import "tailwindcss";
@import "<path>/Unpoly.Blazor.Shadcn/Styles/ui.css";
@source "<path>/Unpoly.Blazor.Shadcn/Components/**/*.razor";
@source "<path>/Unpoly.Blazor.Shadcn/ButtonVariants.cs";
@source "<path>/Unpoly.Blazor.Shadcn/wwwroot/ui.js";   /* Select panel, menus, confirm dialog */
```

Tailwind 3 (the library's recommended release path): list the same files plus the app's Razor/C#
in `content`, and set `darkMode: 'class'`.

## Forms

Posted field names must match the model path: with `[SupplyParameterFromForm] ProfileModel? Model`
the inputs are `Model.Name`, not `Name`.

```razor
@* ✅ *@
<form id="profile" method="post" @formname="profile" @onsubmit="Submit"
      up-submit up-target="#profile" up-fail-target="#profile" up-disable>
    <AntiforgeryToken />

    <FormField For="name" Label="Name" Message="@Error(nameof(ProfileModel.Name))" up-form-group>
        <Input id="name" name="Model.Name" value="@Model!.Name" up-validate />
    </FormField>

    <FormField For="email" Label="Email" Message="@Error(nameof(ProfileModel.Email))" up-form-group>
        <Input id="email" name="Model.Email" type="email" value="@Model.Email" up-validate />
    </FormField>

    <FormField For="plan" Label="Plan">
        <Select id="plan" name="Model.Plan">
            <SelectItem Value="free" Selected="@(Model.Plan == "free")">Free</SelectItem>
            <SelectItem Value="pro" Selected="@(Model.Plan == "pro")">Pro</SelectItem>
        </Select>
    </FormField>

    <Label><Checkbox name="Model.News" value="true" Checked="@Model.News" /> Newsletter</Label>

    <Button>Save</Button>
</form>

@code {
    [CascadingParameter] public HttpContext Ctx { get; set; } = default!;
    [SupplyParameterFromForm(FormName = "profile")] public ProfileModel? Model { get; set; }

    readonly List<ValidationResult> errors = [];
    protected override void OnInitialized() => Model ??= new();

    void Submit()
    {
        Validator.TryValidateObject(Model!, new(Model!), errors, validateAllProperties: true);

        if (Ctx.IsUpValidating()) return;          // before ANY write

        if (errors.Count > 0)
        {
            Ctx.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            Ctx.UpEmit("sonner:toast", new { text = "Could not save", flavor = "error" });
            return;
        }

        // ... save ...
        Ctx.UpEmit("sonner:toast", new { text = "Saved", flavor = "success" });
    }

    string? Error(string field) =>
        errors.FirstOrDefault(e => e.MemberNames.Contains(field))?.ErrorMessage;

    public sealed class ProfileModel
    {
        [Required] public string? Name { get; set; }
        [Required, EmailAddress] public string? Email { get; set; }
        public string Plan { get; set; } = "free";
        public bool News { get; set; }
    }
}
```

| ❌ | Why |
|---|---|
| `<FormField>` with `up-validate` inside and no `up-form-group` | `FormField` is a `div`; Unpoly's form groups are `[up-form-group]`, `fieldset`, `label`, `form`, so validation re-renders the whole form |
| `name="Email"` with a `Model` parameter | nothing binds; every field reads as empty |
| invalid submit answered 200 | Unpoly treats it as success |
| saving before the `IsUpValidating()` check | each changed field runs the real action |
| `@bind-Value` on the SSR web head | there is no client loop; use `name` + `value` |
| `up-target` naming something the failure response does not contain | the errors cannot be shown |
| `UpEmit` followed by a redirect | the event is lost with the 302; answer 200, or render the message on the next page |

Filters are `method="get"` with `up-autosubmit`, so the URL is the state:

```razor
<form method="get" up-target="[data-list]">
    <Input name="q" type="search" aria-label="Search" up-autosubmit
           up-watch-event="input" up-watch-delay="400" />
    <Select name="status" aria-label="Status" up-autosubmit>
        <SelectItem Value="">Any</SelectItem>
        <SelectItem Value="paid">Paid</SelectItem>
    </Select>
    <noscript><Button>Filter</Button></noscript>
</form>
<div data-list>...</div>
```

## Binding

| Host | Text | Select | Checkbox / Switch / Radio |
|---|---|---|---|
| SSR web | `name` + `value="@x"` | `name` + `Selected` on the item | `name` + `value` + `Checked="@x"` |
| Interactive (MAUI) | `@bind-Value` | `@bind-Value` | `@bind-Checked` |

`<Textarea Value="@x" />`: the value is a parameter, not child content.

## Overlays

```razor
@* ✅ content already on the page *@
<SheetTrigger Target="filters" Variant="outline">Filters</SheetTrigger>
<Sheet Id="filters" Side="right">
    <SheetHeader><SheetTitle>Filters</SheetTitle></SheetHeader>
    <SheetFooter><SheetClose>Close</SheetClose></SheetFooter>
</Sheet>

@* ✅ content that must come from the server: a real, bookmarkable route *@
<Button Href="/orders/42/edit" up-layer="new drawer" up-dismissable="button">Edit</Button>

@* ✅ confirm an action without any dialog markup *@
<Button Variant="destructive" data-ask="Delete this order?">Delete</Button>
```

| Component | Backdrop click closes | Escape closes |
|---|---|---|
| `<Dialog>` (`Dismissable` unset) | no | yes |
| `<Dialog Dismissable="true">` | yes | yes |
| `<Dialog Dismissable="false">` | no | no |
| `<Sheet>`, `<Drawer>` (default `true`) | yes | yes |
| `<Sheet Dismissable="false">`, `<Drawer Dismissable="false">` | no | no |
| `<AlertDialog>` | no | yes |

A panel that must be answered is `Dismissable="false"` on a `Dialog`, `Sheet` or `Drawer`, or an
Unpoly overlay with `up-dismissable="button"` or `"false"`. A side overlay is
`up-layer="new drawer" up-position="right"` (default `left`).

- ❌ `up-confirm` for a styled confirm: it calls `window.confirm`.
- ❌ `data-confirm`: Unpoly reads it as `up-confirm`.
- ❌ `data-ask` on a link with `up-instant` (see `GOTCHAS.md`).
- ❌ the same overlay `Id` on the page and in a layer above it.

Confirm-button labels: `window.shadcnUi = { confirmText: 'Đồng ý', cancelText: 'Huỷ' }`.

## Fragment updates

```razor
@* ✅ only the form that was submitted *@
<form method="post" @formname="follow" @onsubmit="Follow" up-target=":origin">...</form>

@* ✅ append rows and replace the trigger *@
<a href="/orders?page=2" up-target="[data-list]:after, .more">More</a>

@* ✅ a region inside page chrome that a link or form may target *@
<UpChrome Provides=".cart-badge"><span class="cart-badge">@count</span></UpChrome>
```

- The selector must exist in the current page **and** in the response.
- Target a `data-` attribute or an `id` you own, never a library class: the generator may change it.
- Anything inside `<UpChrome>` that can be targeted needs `Provides`.
- Swap a whole component, trigger and panel together. Replacing only a `DropdownMenuContent` or a
  `TabsContent` leaves its trigger disconnected.

## Compilers

For behaviour no element and no attribute provides. App script, in `<head>` after `<UnpolyHead />`,
with `defer`.

```js
// ✅ compute from a deadline, so a swap or a sleeping tab cannot drift it
const tick = (element, data) => {
  element.textContent = Math.max(0, Math.round((Date.parse(data.until) - Date.now()) / 1000)) + ' s'
}
up.compiler('[data-countdown]', (element, data) => {
  const timer = setInterval(() => tick(element, data), 1000)
  return () => clearInterval(timer)
})
```

```razor
<Badge data-countdown up-data='{ "until": "2027-01-01" }'>…</Badge>
```

- ❌ `DOMContentLoaded`: never sees swapped-in DOM.
- ❌ no destructor for a `setInterval`, or a listener on `window`/`document`: one more per swap.
- ❌ `document.querySelector` from a compiler: it can reach another layer. Start from `element`, or
  `up.fragment.get(selector, { origin: element })`.
- ❌ `<script>` in a page body: it runs again on each swap.
- `ui.js` puts only `toast`, `alertDialog`, `showDialog`, `closeDialog` and `shadcnMotion` on
  `window`; do not reuse those names.

## Theming

A theme is the shadcn variables, in `:root` or a `[data-theme="name"]` block; dark mode is the
`.dark` class. The library's `themes/` holds worked examples.

```css
:root {
    --primary: #a02742;
    --radius: 0.5rem;
    --control-h: 2.875rem;   /* height of every control: h-control */
    --control-text: 15px;    /* its font size: text-control */
}
```

Also this library's: `--radius-control`, `--surface-border`, `--elevation-1..4`, `--ease-ui`,
`--duration-ui`. Unpoly's overlays are already styled on the same tokens: override tokens, do not
write `up-modal` CSS. ❌ editing `@theme` or `ui.css` in the library.

## Class and attributes

`Class` is merged with tailwind-merge: the caller wins.

```razor
<Button Class="h-12 w-full">✅ h-12 replaces h-control</Button>
<Button Class="!h-12">❌ no `!` needed</Button>
<Input Class="max-w-xs" data-testid="q" aria-describedby="hint" />   @* ✅ splatted *@
```

For your own utilities that must take part in conflict resolution, call
`ClassMerge.Configure(...)` once at startup. For something that should *look* like a button but is
not one, use `ButtonVariants.Of(variant, size, extra)`.

`data-x="@flag"` with a `bool` renders a valueless attribute or nothing. When CSS or a test
matches a value, write `data-x="@(flag ? "true" : null)"`.
