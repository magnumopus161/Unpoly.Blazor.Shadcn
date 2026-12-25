using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Unpoly.Blazor.Shadcn.Behaviour;

/// <summary>Keys a reader expects of tabs, menus, pickers and palettes.</summary>
[Collection(DemoCollection.Name)]
[Trait("Module", "Forms")]
public class WidgetKeyboardTests(DemoFixture fixture) : DemoPage(fixture)
{
    async Task MountAsync(string html)
    {
        await GoAsync("/components/dialog");
        await Page.EvaluateAsync("""
            (html) => {
              const host = document.createElement('form');
              host.id = 'probe';
              host.style.cssText = 'position:fixed;top:0;left:0;z-index:999;background:white';
              host.innerHTML = html;
              document.body.append(host);
              up.hello(host);
            }
            """, html);
    }

    Task<T> EvalAsync<T>(string script) => Page.EvaluateAsync<T>(script);

    static string Tabs(string orientation) =>
        $"<div data-slot='tabs' data-orientation='{orientation}'><div data-slot='tabs-list'>"
        + "<button type='button' data-slot='tabs-trigger' data-value='a' id='probe-a'>A</button>"
        + "<button type='button' data-slot='tabs-trigger' data-value='b' id='probe-b'>B</button></div></div>";

    [SkippableTheory]
    [InlineData("horizontal", "ArrowLeft")]
    [InlineData("vertical", "ArrowUp")]
    public async Task The_back_arrow_on_the_first_tab_goes_to_the_last(string orientation, string key)
    {
        RequireDemo();
        await MountAsync(Tabs(orientation));
        await Page.Locator("#probe-a").FocusAsync();

        await Page.Keyboard.PressAsync(key);

        await Expect(Page.Locator("#probe-b")).ToBeFocusedAsync();
    }

    const string Menu =
        "<button type='button' data-slot='dropdown-menu-trigger' data-target='probe-menu' popovertarget='probe-menu' id='probe-open'>Open</button>"
        + "<div id='probe-menu' popover data-slot='dropdown-menu-content' role='menu'>"
        + "<button type='button' data-slot='dropdown-menu-item' tabindex='-1' id='probe-copy'>Copy</button>"
        + "<button type='button' data-slot='dropdown-menu-item' tabindex='-1' id='probe-paste'>Paste</button>"
        + "</div>";

    async Task OpenByKeyboardAsync()
    {
        await MountAsync(Menu);
        await Page.Locator("#probe-open").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Page.Locator("#probe-copy")).ToBeFocusedAsync();
    }

    [SkippableFact]
    public async Task Opening_a_menu_with_Enter_focuses_its_first_item()
    {
        RequireDemo();
        await OpenByKeyboardAsync();
        AssertQuiet();
    }

    [SkippableFact]
    public async Task Typing_a_letter_in_a_menu_moves_to_the_item_starting_with_it()
    {
        RequireDemo();
        await OpenByKeyboardAsync();

        await Page.Keyboard.PressAsync("p");

        await Expect(Page.Locator("#probe-paste")).ToBeFocusedAsync();
    }

    [SkippableFact]
    public async Task Tab_closes_a_menu()
    {
        RequireDemo();
        await OpenByKeyboardAsync();

        await Page.Keyboard.PressAsync("Tab");

        await Expect(Page.Locator("#probe-menu")).ToBeHiddenAsync();
    }

    [SkippableFact]
    public async Task An_arrow_key_in_a_popover_calendar_leaves_it_open()
    {
        RequireDemo();
        await MountAsync(
            "<button type='button' popovertarget='probe-cal' id='probe-open'>Pick</button>"
            + "<div id='probe-cal' popover><div data-slot='calendar'>"
            + "<input type='radio' name='day' value='2026-01-01' id='probe-d1'>"
            + "<input type='radio' name='day' value='2026-01-02' id='probe-d2'></div></div>");
        await Page.Locator("#probe-open").ClickAsync();
        await Page.Locator("#probe-d1").FocusAsync();

        await Page.Keyboard.PressAsync("ArrowRight");

        Assert.True(await EvalAsync<bool>("() => document.getElementById('probe-cal').matches(':popover-open')"));
    }

    [SkippableFact]
    public async Task A_command_palette_marks_the_highlighted_item_selected()
    {
        RequireDemo();
        await MountAsync(
            "<div data-slot='command'><input data-slot='command-input' id='probe-input'>"
            + "<div data-slot='command-list'><div data-slot='command-item' role='option'>One</div>"
            + "<div data-slot='command-item' role='option' id='probe-two'>Two</div></div></div>");
        await Page.Locator("#probe-input").FocusAsync();

        await Page.Keyboard.PressAsync("ArrowDown");

        await Expect(Page.Locator("#probe-two")).ToHaveAttributeAsync("aria-selected", "true");
    }

    [SkippableFact]
    public async Task A_pressed_toggle_reports_it()
    {
        RequireDemo();
        await MountAsync("<label data-slot='toggle'><input type='checkbox' role='button' aria-pressed='false'>Bold</label>");

        await Page.Locator("#probe [data-slot='toggle']").ClickAsync();

        await Expect(Page.Locator("#probe input")).ToHaveAttributeAsync("aria-pressed", "true");
    }

    [SkippableFact]
    public async Task Resetting_a_form_restores_the_combobox_value()
    {
        RequireDemo();
        await MountAsync(
            "<div data-slot='combobox' data-target='probe-list'>"
            + "<input type='hidden' name='fruit' value='' data-combobox-value id='probe-value'>"
            + "<button type='button' data-slot='combobox-trigger' popovertarget='probe-list' id='probe-open'>"
            + "<span data-slot='combobox-value'>Pick</span></button>"
            + "<div id='probe-list' popover data-slot='combobox-content'><div data-slot='combobox-list' role='listbox'>"
            + "<button type='button' data-slot='combobox-item' data-value='apple' role='option'>Apple</button>"
            + "</div></div></div>");
        await Page.Locator("#probe-open").ClickAsync();
        await Page.Locator("#probe-list [data-slot='combobox-item']").ClickAsync();

        await EvalAsync<object>("() => document.getElementById('probe').reset()");

        await Expect(Page.Locator("#probe [data-slot='combobox-value']")).ToHaveTextAsync("Pick");
    }
}
