# Component notes

## Contents
Where the state lives · Smaller than upstream · Code presentation · Motion-driven components

Behaviour differences from shadcn/ui, per component. Parameters are in `API.md`.

## Where the state lives

| Component | shadcn / Radix | Here |
|---|---|---|
| `Dialog`, `AlertDialog` | portal + overlay + focus trap in JS | native `<dialog>`; `<DialogTrigger Target="id">` opens it |
| `Accordion` | reducer + `data-state` | `<details>`; same `Name` on each `<AccordionItem>` = `type="single"` |
| `DropdownMenu` | Popper + portal | `[popover]`; `<DropdownMenuTrigger Target="id">` |
| `Tooltip` | Popper | `[popover]`, opens on hover **and** focus |
| `Select` | listbox of divs + hidden input | a real `<select>`; options are `<SelectItem>` |
| `Checkbox`, `Switch`, `RadioGroupItem` | `<button role=…>` + hidden input | the real `<input>`, styled |
| `Tabs` | React state | a compiler; inactive panels use `hidden`, so their fields still post |
| `Sonner` | its own renderer | Toastify; call `toast(...)`, `toast.error(...)` — same shape |
| `Slider` | five divs + a roving tab index | `<input type="range">`; the track, fill and thumb are the browser's own three parts |
| `Carousel` | embla | CSS scroll-snap; it still swipes with scripting off, and only the arrows go quiet |
| `Resizable` | react-resizable-panels | a `role="separator"` the arrow keys move, writing flex-grow |
| `ContextMenu` | Radix + a right-click handler | one `contextmenu` listener, which covers the menu key and long-press too |
| `Menubar` | Radix roving focus | `[popover]` + arrow keys along the bar, and hover-to-switch once one is open |
| `NavigationMenu` | one shared animated viewport | each panel its own `[popover]` — no cross-fade, no clipping, no z-index |
| `Drawer` | vaul | `<dialog>` plus a pointer drag: past a third of the panel it closes |
| `Combobox` | its own state | a real `<input type="hidden">`, so the form posts it |
| `Sidebar` | React context + a cookie | the cookie alone; the server reads it and the first paint is right |
| `Calendar` | react-day-picker | a `<table>` of radio inputs; the browser supplies the arrow keys |
| `Chart` | recharts | the `--color-*` declarations only — what draws is yours |
| `MessageScroller` | a scroll observer | `overflow-anchor`, which the browser has had since 2018 |
| `Command` | cmdk, a filtered virtual list | every item is in the DOM as a real link; a compiler hides the ones that do not match |

`Command` filters in the browser because the server already sent the list. When the list is a
catalogue rather than a menu, put `up-autosubmit` and `up-target` on `<CommandInput>` and let the
server answer — `<CommandList>` is the fragment it swaps, and the markup is otherwise identical.
`<CommandDialog Key="mod+k">` binds the shortcut; `mod` is ⌘ on a Mac and Ctrl everywhere else.

`<Combobox Multiple Creatable>` is the free-form tag field: Enter or a comma in the
`<ComboboxChipInput>` makes a chip of the typed text (or chooses the row it names), posted under
the `<ComboboxChips Name>` like any other chip. The chip is made by script, so give the chip input
the same `name` too — with scripting off the typed `a, b` then still posts, and the server must
split every value of that name on commas, trim, and drop blanks and duplicates.

`Select` has **no** `<SelectTrigger>` / `<SelectValue>` / `<SelectContent>`: the native element is
all three. Write `<Select name="kind"><SelectItem Value="a">A</SelectItem></Select>`.

## Where a family is deliberately smaller than upstream

Three, all listed with the reason in the `scaffold-components` .NET command:

- **`Slider` has one thumb.** A range with a lower and an upper bound is two inputs with two
  names — which is also what a server wants to read, so the honest shape and the useful one
  agree. Two thumbs would mean rebuilding the control Radix rebuilt.
- **`NavigationMenu` has no viewport or indicator.** Radix animates every panel through one
  shared viewport so they cross-fade into each other; that needs a measured height and a motion
  attribute per panel. Each panel here is its own popover in the top layer instead — no
  cross-fade, and in exchange nothing clips it and there is no z-index to lose.
- **`Chart` draws nothing.** `ChartContainer` upstream declares one custom property per series
  and then carries a wall of `[&_.recharts-*]` selectors. The first half is kept; a real charting
  library, when you need one, renders inside it and reads the same properties. Until then a
  `<table>` with a percentage height per bar reads to a screen reader, prints, and needs nothing
  loaded — the demo's Analytics block is the worked example.

  Pick by what the reader does: reads only the shape, in a cell or KPI strip → `Sparkline`;
  reads individual bars, or needs axes, tooltips, stacking or a second series → `EBarChart`
  (or another chart) from `Unpoly.Blazor.Shadcn.ECharts`; a long calendar-shaped series →
  `Heatmap`. `Heatmap.CellRadius` and `BentoGrid.RowClass`
  take a literal class written at the call site — an interpolated one is never generated.

## Code presentation

- **`CodeBlock`** accepts a `Code` string for a single file, or `Files` (`CodeBlockFile`
  filename/language/code records) for a multi-file block. `DefaultFile` selects the initial
  filename. Never put literal code in `ChildContent`: Razor interprets markup like `<Button>`
  as a component. Shiki is lazy-loaded for syntax colouring. `ShowFileLineNumbers` and
  `SyntaxHighlighting` control the multi-file display; `HighlightNotations` interprets
  `[!code highlight]`, `[!code ++]`, `[!code --]`, `[!code focus]` and `[!code word:term]`.
  Copy reads the selected file's original source, not Shiki's decorated DOM.
- **`Snippet`** accepts `IReadOnlyList<SnippetItem>` with unique labels. `TabContent` and
  `PanelContent` let callers customize the display; copying still uses `SnippetItem.Code`.
  `DefaultValue` selects the initial tab. The browser emits `snippet:copy` with `detail.value`
  or `snippet:error` when writing to the clipboard fails. Native focus/arrow-key tab handling
  comes from the shared `Tabs` compiler.

## Motion-driven components

Movement that upstream does with framer-motion is done here with Motion (motion.dev), the same
engine without React, vendored at `_content/Unpoly.Blazor.Shadcn/motion/motion.js` and loaded
by `ui.js` only when a component that uses it is on the page. Nothing to add to a layout. Every
such component works with scripting off and keeps still under `prefers-reduced-motion`.

- **`FloatingDock`** (Aceternity) takes `FloatingDockItem` children: `Title`, `Href`, and the
  icon as `ChildContent`. The children are rendered **twice** — once on the shelf, once in the
  phone menu — so an `id` inside an item's content is a duplicate id. `DesktopClass` and
  `MobileClass` are upstream's `desktopClassName`/`mobileClassName` and merge with the recipe:
  `DesktopClass="md:hidden" MobileClass="md:block"` keeps the phone layout at every width.
- **`FloatingNav`** (Ruixen) takes `FloatingNavItem` children: icon as `ChildContent`, `Label`,
  `Href` (a link; without it a button) and `Active`. It does **not** pin itself to the window as
  upstream does — put `Class="fixed inset-x-0 bottom-4 z-50 mx-auto"` on it for that, and pad
  the page's bottom. The pill is drawn inside the `Active` item by the server; mark exactly one.
- **`BottomMenu`** (useLayouts) takes `BottomMenuItem` children: `Value` (required), `Label`,
  `IconContent` for the bar and `ChildContent` for the panel. Each panel is a `[popover]`, so one
  is open at a time and outside click and Escape close it without code. Like FloatingDock the
  children render twice, so no `id` inside an item.
- **`FrequentlyAskedQuestions`** (ScrollX) takes `Title`, `Description`, `SupportEmail` and
  `Items` (`FaqItem(Question, Answer)` records). The headline is an `h2`; `HeadingLevel="1"` when
  the section is the whole page. The answers are this library's `Accordion`.
- **`BottomNavBar`** (after Arunachalam) takes `BottomNavBarItem` children: icon as
  `ChildContent`, `Label`, `Href` (a link; without it a button) and `Active`. Only the active
  tab shows its name; the others keep it folded in the markup as their accessible name, so do
  not add an `aria-label`. `StickyBottom` pins the bar above the window's bottom edge.
- **`LogoCloud`** (after Nexus UI) takes `LogoCloudItem` children — each one logo that names
  itself (`<img alt>`, `<svg>` with a title, or a wordmark). `Variant` is `default`, `row`,
  `marquee`, `spotlight`, `blur` or `swap`. The marquee is CSS only, renders the list twice
  (second copy `inert`), and needs one copy at least as wide as the cloud; set its speed with
  `style="--logo-cloud-duration: 20s"`. `swap` shows `Visible` logos (default 6) in fixed cells
  and rotates the rest in; logos past `Visible` are hidden with scripting off, so order matters.
- **`PricingTable`** (after Kokonut UI) takes `Plans` (`PricingPlan(Name, MonthlyPrice,
  YearlyPrice) { Popular = true }`) and `Features` (`PricingFeature(Name, IncludedFrom)`, a
  feature included from that plan onwards — list plans cheapest first). It is a **GET form**:
  `Action` receives `plan` and `billing`, and `Billing` / `SelectedPlan` set what is checked, so
  a page can hand the query straight back in. Do not wire an `@onclick` for the choice — the
  radios are the state. `Currency` prefixes every price.

These three were built from their 21st.dev descriptions, not their source: the idea matches,
the details are this library's.

- **`GrowthBusiness`** and **`SubscriptionDetails`** are ui-layouts' pricing sections (MIT),
  ported class for class. Both take `Plans` as `PricingTier(Name, Description, MonthlyPrice,
  YearlyPrice, Features) { Featured, Href }` and default to upstream's plans and copy; both
  start on upstream's billing (`yearly` and `monthly`) unless `Billing` says otherwise. The
  billing control is a real checkbox / radio pair and every price is written twice, so it works
  without script; ui.js adds NumberFlow's digit roll and the timeline entrance. Their palette is
  upstream's fixed light one — they stay light on a dark page. `SubscriptionDetails` fetches
  no photo unless `FeaturedImage` is given; `Question="@null"` drops the row under the cards.
  Both are `min-h-screen` like upstream; `Class="min-h-0"` inside a page.
