# Gotchas

## Contents
Writing Razor · Behaviour · Known library bugs · Security · Build and styling · Testing

## Writing Razor

- Component attributes cannot mix text and C#: `id="@($"row-{item.Id}")"`. Same for a literal at
  sign: `placeholder="@("you@acme.co")"`, because `@@` fails with RZ9986 on a component.
- A local called `code`, `page`, `functions`, `using` or `inherits` collides with a Razor directive
  (`@page.Total` is a misplaced `@page`). Use `found`, `number`, `result`.
- `InputFile`, `InputText`, `InputNumber` are Blazor's own components; do not reuse those names.
- Trigger and content agree by string: `Target="x"` and `Id="x"`. A mismatch fails silently.
- `<Badge>` has four variants; an unknown one is rendered without complaint.
- Never put literal code in `<CodeBlock>`'s child content: Razor reads `<Button>` as a component.
  Pass `Code="..."` or `Files`.
- `<Combobox Multiple Creatable>`: give `<ComboboxChipInput>` the same `name` as the chips so it
  posts without script, and split posted values on commas server-side.
- A `<Skeleton>` rendered by the server is never seen. Put it in a `<template>` in the layout and
  use `up-placeholder`.

## Behaviour

- `ui.js` chooses Unpoly or its own observer once, when it runs. Run before Unpoly, it is not
  re-run for swapped fragments by Unpoly.
- `toast()` needs `toastify.js`; without it you only get a console warning.
- From the server only `sonner:toast` (`text`, `flavor`) and `cart:changed` raise toasts, and only
  when the event carries `text`.
  `flash:show` does nothing unless your app listens. `data-toast` is a demo script, not part of
  the library.
- `UpEmit`'s event name is the `type` field, so a `type` you pass is overwritten. Use `flavor`.
- Without Unpoly, load `ui.js` before `echarts.js` and `map.js`: they register through it.
- Without JS a collapsed offcanvas `Sidebar` stays in the tab order.
- `up-keep` on a `<Select>` carries the chosen value into the new element, not the element itself.
- Opening an Unpoly overlay closes any open modal `<dialog>`.
- Maintainers: `ui.js` must stay inside its IIFE. A global `const` colliding with an app's
  function kills the whole file silently.

## Known library bugs

Verified 2026-12-25 by audit, open then. These are defects, not intended usage: check the source
before working around one, and delete the entry once fixed.

### Form controls

| Symptom | Do |
|---|---|
| `<InputOtp>` posts empty without JS | `<Input inputmode="numeric">` if it must work without script |
| `form.reset()` leaves `Combobox` showing one value and posting another | swap a fresh form from the server |
| `<Combobox>` cannot change value without JS | `<NativeSelect>` when no-JS must work |
| `FileUpload` `Required` with an existing `Value` blocks submit until a file is picked again | set `Required` only when `Value` is empty |
| `required`, `form`, `id`, `up-validate` land on a wrapper, not the input: `Toggle`, `ToggleGroupItem`, `RadioCard`, `InputOtp`, `ColorPicker`, multi-thumb `Slider`, `FileUpload` | put them on the `<form>`, or use a plain control |
| `<Calendar CaptionLayout="dropdown">` inside a `<form>` nests a form, which the browser drops | keep the calendar outside the form |

### Components and styling

| Symptom | Do |
|---|---|
| `<Select Value="b">` without `ValueChanged` selects nothing on static SSR | `selected` on the matching `<SelectItem>` |
| Your `style="..."` replaces the internal one: `ToggleGroup` loses its gap, `Chart` its colours | style a wrapper |
| `Class="px-0"` does not beat a component's `ps-*`/`pe-*` (nor `inset-x-0` its `start-*`) | pass `ps-0 pe-0` |
| `<HoverCardContent SideOffset>` has no effect | |
| `<Button Href="..." disabled>` is still clickable | do not render the link |
| RTL: `Sheet` borders and `Side="left"` are wrong, a collapsed offcanvas `Sidebar` stays visible | check RTL pages by hand |
| `FileInput`, `FolderPicker`, `AssetPicker`, `MediaLightbox` get a new random `Id` each render | pass `Id` when `up-target` or `up-validate` points at it |
| Two `<Calendar>` without `Name` share an id and change month together | give each a `Name` |

### Accessibility and keyboard

Shadcn parity is the goal, not yet the fact: test the keyboard before relying on a widget.

| Symptom | Do |
|---|---|
| Attributes passed to Dialog, Sheet, Drawer go to the inner panel, not `<dialog>` | name the dialog with its `Title` component |
| Tab does not close a menu; menus have no typeahead | |
| `Select` has no typeahead | `<NativeSelect>` where this matters |
| Date picker closes on the first arrow key | `<Input type="date">` |
| `Toggle` `aria-pressed` never changes | |
| `Combobox`: ArrowUp can pick the wrong item; `Command` sets no `aria-selected` | |
| Toast timer keeps running under keyboard focus | do not put the only copy of a message or action in a toast |
| Without JS, Dialog/Sheet/Drawer triggers do nothing and Tabs show only the default panel | link to a real page for anything essential |

## Security

- `Href` on components is not filtered: reject `javascript:` and other schemes in user-supplied URLs.
- `FileUpload` size and type checks run in the browser only; check again on the server.
- An `up-validate` request runs your handler's validation: do not evaluate coupons or other
  guessable secrets there.
- Bundled vendors with published advisories, not updated then: MapLibre 4.7.1 (CVE-2026-85061,
  XSS; fixed 5.24.1, meanwhile `attributionControl: false`), ECharts 5.6.1 (lines-series tooltip
  XSS; fixed 6.1.0: never feed it untrusted names), Prism (CVE-2024-53382; no component loads it).

## Build and styling

- Unstyled Select panel, dropdown or confirm dialog, only in production: `ui.js` is missing from
  the Tailwind scan.
- `dark:` utilities following the OS instead of `.dark`: `darkMode: 'class'` (v3) or the
  `@custom-variant dark` from `ui.css` is missing.
- Near-black borders: the `* { border-color: var(--border) }` base rule is missing.
- Heatmap `CellRadius` and BentoGrid `RowClass` take a literal class; an interpolated one is never
  generated.
- `FloatingDock` and `BottomMenu` render their children twice: no `id` inside an item.

## Testing

- bUnit cannot pass `[SupplyParameterFromForm]` as a parameter: assign the property on
  `page.Instance` after rendering, then submit.
- Blazor HTML-encodes dynamic text; decode before asserting on non-ASCII strings.
- Prefer `data-slot`, `data-variant`, role and name over class strings in selectors.
