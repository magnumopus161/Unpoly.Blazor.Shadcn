---
name: shadcn-unpoly
description: Use when writing or reviewing Razor markup in a Blazor app that references Unpoly.Blazor.Shadcn - components such as Button, Input, FormField, Select, Checkbox, Combobox, Dialog, AlertDialog, Sheet, Drawer, DropdownMenu, Tabs, Accordion, Table, Command or toast(); translating shadcn/ui React into Blazor; styling with Class or theme tokens; writing an up.compiler next to these components; or debugging an unstyled component, a dialog or menu that does not open or close, an ignored override class, a toast without an icon, or a control that dies after a fragment swap.
---

# shadcn/ui for Unpoly.Blazor

It is shadcn/ui ported to Blazor **static SSR**: same tokens, class strings and `data-slot`, ARIA as the goal (gaps: `GOTCHAS.md`).
Write the shadcn markup you know, then translate it. State lives in native elements and in the
URL, not in client-side component state.

**Read before writing markup:**

| File | Open it when |
|---|---|
| `RECIPES.md` | writing a form, binding, overlay, fragment update, compiler, theme or class override |
| `GOTCHAS.md` | something renders but does not behave, or before using Select, Dialog, toast, ContextMenu, DatePicker, charts or maps |
| `API.md` | any parameter name you are not certain of (generated; do not edit) |
| `BLOCKS.md` | building a whole screen section (sign in, data table, checkout, settings) |
| `COMPONENTS.md` | special components (CodeBlock, Sidebar, FloatingDock, PricingTable, Chart) |

The server side (`Ctx.UpEmit`, `IsUpValidating`, `UpChrome`) is the `unpoly-blazor` skill.

## Translation

| React | Razor |
|---|---|
| `<Button variant="destructive" size="sm">` | `<Button Variant="destructive" Size="sm">` |
| `className="w-full"` | `Class="w-full"` |
| `{children}` | nest the markup (`ChildContent`) |
| `onClick`, `onChange` | a form posts, a link navigates. `OnClick` and `@bind-*` work only on an interactive host (MAUI) |
| `<Button asChild><Link href>` | `<Button Href="/x">` (also `Badge`, `DropdownMenuItem`, `PaginationLink`) |
| `open` / `onOpenChange` | `Target="id"` on the trigger, `Id="id"` on the content |
| `<SelectTrigger>` `<SelectValue>` `<SelectContent>` | none: `<Select name="x"><SelectItem Value="a">A</SelectItem></Select>` |
| `<FormField render={...}>` | `<FormField Label="..." Description="..." Message="..." For="...">` |
| `TooltipProvider` | none |
| any other prop | write the HTML attribute; unmatched ones are splatted onto the root |

## Rules that prevent most mistakes

1. **Never guess a parameter.** An unknown one is not an error: it is splatted as an HTML
   attribute and does nothing. Check `API.md`.
2. **Parameter names match case-insensitively.** `value=`, `type=`, `class=`, `href=`,
   `checked=`, `name=` on a component that declares `Value`, `Type`, `Class`, `Href`, `Checked`
   or `Name` set the parameter. For a `bool` parameter the value is C#.
3. **`<Button>` submits by default** (`Type="submit"`). Any other button in a form needs
   `Type="button"`. `TabsTrigger`, `DialogClose` and `DropdownMenuItem` already set it.
4. **Attributes on a component cannot mix text and C#.** `id="row-@item.Id"` fails on
   `<Input>`; write `id="@($"row-{item.Id}")"`.
5. **`up-*`, `name`, `id`, `aria-*`, `data-*` are plain HTML** on the component. No wrapper, no
   helper.
6. **Content from the server in an overlay: `up-layer="new ..."`. Content already on the page:
   `<Dialog>`, `<Sheet>`, `<Drawer>`.**
7. **Native element first, Unpoly attribute second, `up.compiler` with a destructor last.**
8. **Never edit the library's class literals** or other generated files from an app. Override with
   `Class` or a token.
9. **Toasts from the server need `flavor`:**
   `Ctx.UpEmit("sonner:toast", new { text = "Saved", flavor = "success" })`.

## Red flags

| Thought | Reality |
|---|---|
| "I'll pass `Open` / `OnOpenChange` / `onSelect` to the dialog" | No client state. See the translation table. |
| "There must be a `window.ui.toast({...})`" | It is `toast(text, { type })`, `toast.error(text)`, or the server event above. |
| "`FormField` is a form group for `up-validate`" | It is a plain `div`. Add `up-form-group`. |
| "I'll fix the spacing inside the component file" | Class strings are generated; the next sync reverts it. |

## Components first

Reach for a component before hand-rolling: navigation row `<Item Href>`, status `<Badge>` (four
variants; a fifth state is a dot plus text), filters a GET form of `<Input>` and `<Select>`, tabs
that change the URL are links (`<Tabs>` is only for panels on one page). Plain markup is for
layout, semantic wrappers, text and SVG.

`<Icon Name="chevron-down">` takes a Lucide name as a string; a wrong one renders an empty box.
Check `tools/icons.txt` in the library; maintainers add one with `gen-icons --add <name>`.

Maintaining the library itself (adding a component, demos, generators, parity): follow
`AGENTS.md` at the library's repository root.
