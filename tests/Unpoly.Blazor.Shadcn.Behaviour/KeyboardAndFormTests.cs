using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Unpoly.Blazor.Shadcn.Behaviour;

/// <summary>What the keyboard does, and what a form ends up posting.</summary>
/// <remarks>Markup is mounted on a demo page, as in <see cref="LifecycleTests"/>.</remarks>
[Collection(DemoCollection.Name)]
[Trait("Module", "Forms")]
public class KeyboardAndFormTests(DemoFixture fixture) : DemoPage(fixture)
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

    const string Menu =
        "<button type='button' data-slot='dropdown-menu-trigger' data-target='probe-menu' popovertarget='probe-menu'>Open</button>"
        + "<div id='probe-menu' popover data-slot='dropdown-menu-content' role='menu'>"
        + "<label data-slot='dropdown-menu-checkbox-item' role='menuitemcheckbox' aria-checked='false' tabindex='-1' id='probe-check'>"
        + "<input type='checkbox' class='sr-only' tabindex='-1'>Bold</label>"
        + "<button type='button' data-slot='dropdown-menu-sub-trigger' aria-haspopup='menu' data-target='probe-sub' popovertarget='probe-sub' id='probe-more'>More</button>"
        + "<div id='probe-sub' popover data-slot='dropdown-menu-sub-content' role='menu'>"
        + "<button type='button' data-slot='dropdown-menu-item' tabindex='-1' id='probe-inner'>Inner</button></div>"
        + "</div>";

    // The menu focuses its own panel once it has opened; a test that moves focus waits for that.
    async Task OpenMenuAsync()
    {
        await Page.Locator("#probe [data-slot='dropdown-menu-trigger']").ClickAsync();
        await Expect(Page.Locator("#probe-menu")).ToBeFocusedAsync();
        // A pointer left resting on the menu highlights rows by itself, and closes submenus.
        await Page.Mouse.MoveAsync(900, 600);
    }

    async Task OpenSubmenuAsync()
    {
        await MountAsync(Menu);
        await OpenMenuAsync();
        await Page.Locator("#probe-more").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Page.Locator("#probe-sub")).ToBeVisibleAsync();
        await Page.WaitForTimeoutAsync(200);
    }

    [SkippableFact]
    public async Task The_forward_arrow_moves_focus_into_a_submenu()
    {
        RequireDemo();
        await OpenSubmenuAsync();

        await Expect(Page.Locator("#probe-inner")).ToBeFocusedAsync();
        AssertQuiet();
    }

    [SkippableFact]
    public async Task The_back_arrow_returns_focus_to_the_row_that_opened_the_submenu()
    {
        RequireDemo();
        await OpenSubmenuAsync();

        await Page.Keyboard.PressAsync("ArrowLeft");

        await Expect(Page.Locator("#probe-more")).ToBeFocusedAsync();
        AssertQuiet();
    }

    [SkippableFact]
    public async Task Space_on_a_checkbox_row_reports_it_checked()
    {
        RequireDemo();
        await MountAsync(Menu);
        await OpenMenuAsync();
        await Page.Locator("#probe-check").FocusAsync();

        await Page.Keyboard.PressAsync("Space");

        Assert.Equal("true", await EvalAsync<string>("() => document.getElementById('probe-check')?.ariaChecked"));
        AssertQuiet();
    }

    [SkippableFact]
    public async Task Enter_on_an_option_leaves_the_select_closed()
    {
        RequireDemo();
        await MountAsync("<select data-slot='select' name='s'><option value='a'>A</option><option value='b'>B</option></select>");
        var trigger = Page.Locator("#probe [data-slot='select-trigger']");
        await trigger.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");

        await Page.Keyboard.PressAsync("Enter");

        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        AssertQuiet();
    }

    [SkippableFact]
    public async Task The_drawn_select_button_takes_the_name_of_the_field_label()
    {
        RequireDemo();
        await MountAsync("<label for='probe-s'>Country</label><select id='probe-s' data-slot='select'><option>VN</option></select>");

        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Country" })).ToBeVisibleAsync();
        AssertQuiet();
    }

    [SkippableFact]
    public async Task A_one_time_code_from_the_server_is_shown_in_the_boxes()
    {
        RequireDemo();
        await MountAsync("<div data-slot='input-otp'><input type='hidden' name='code' value='123' data-otp-value>"
            + "<input data-slot='input-otp-slot'><input data-slot='input-otp-slot'><input data-slot='input-otp-slot'></div>");

        Assert.Equal("123", await EvalAsync<string>(
            "() => [...document.querySelectorAll('#probe [data-slot=input-otp-slot]')].map((b) => b.value).join('')"));
        AssertQuiet();
    }

    [SkippableFact]
    public async Task A_disabled_date_picker_posts_nothing()
    {
        RequireDemo();
        await MountAsync("<input data-slot='date-picker' name='day' value='2026-03-10' disabled>");

        Assert.False(await EvalAsync<bool>("() => new FormData(document.getElementById('probe')).has('day')"));
        AssertQuiet();
    }

    [SkippableFact]
    public async Task An_empty_required_date_picker_makes_the_form_invalid()
    {
        RequireDemo();
        await MountAsync("<input data-slot='date-picker' name='day' required>");

        Assert.False(await EvalAsync<bool>("() => document.getElementById('probe').checkValidity()"));
        AssertQuiet();
    }

    const string RangeField = "<input data-slot='date-picker' data-range name='from' data-end-name='to' "
        + "value='2026-03-10' data-end-value='2026-03-12'>";

    const string Posted = "() => new URLSearchParams(new FormData(document.getElementById('probe'))).toString()";

    ILocator Day(int day) => Page.Locator(
        $".air-datepicker-cell.-day-[data-year='2026'][data-month='2'][data-date='{day}']:not(.-other-month-)");

    [SkippableFact]
    public async Task Closing_an_open_ended_range_without_picking_leaves_it_open()
    {
        RequireDemo();
        await MountAsync("<input data-slot='date-picker' data-range name='from' data-end-name='to' value='2026-03-10'>");
        await Page.Locator("#probe input[data-slot='date-picker']").ClickAsync();
        await Expect(Day(10)).ToBeVisibleAsync();

        await Page.Locator("#probe input[data-slot='date-picker']").BlurAsync();
        await Expect(Page.Locator(".air-datepicker.-active-")).ToHaveCountAsync(0);

        Assert.Equal("from=2026-03-10&to=", await EvalAsync<string>(Posted));
        AssertQuiet();
    }

    async Task OpenEmptyRangeAsync()
    {
        await MountAsync(RangeField);
        await EvalAsync<object>(
            "() => document.getElementById('probe').addEventListener('change', () => window.changes = (window.changes || 0) + 1)");
        await Page.Locator("#probe input[data-slot='date-picker']").ClickAsync();
    }

    [SkippableFact]
    public async Task A_range_date_picker_posts_both_ends_under_their_names()
    {
        RequireDemo();
        await MountAsync(RangeField);

        Assert.Equal("from=2026-03-10&to=2026-03-12", await EvalAsync<string>(Posted));
        AssertQuiet();
    }

    [SkippableFact]
    public async Task The_first_day_of_a_new_range_tells_the_form_nothing()
    {
        RequireDemo();
        await OpenEmptyRangeAsync();

        await Day(20).ClickAsync();
        // Air Datepicker reports a selection on a later tick, so there is nothing to wait for but time.
        await Page.WaitForTimeoutAsync(300);

        Assert.Equal(0, await EvalAsync<int>("() => window.changes || 0"));
        AssertQuiet();
    }

    [SkippableFact]
    public async Task The_second_day_of_a_range_posts_both_ends()
    {
        RequireDemo();
        await OpenEmptyRangeAsync();

        await Day(20).ClickAsync();
        await Day(24).ClickAsync();
        await Page.WaitForFunctionAsync("() => (window.changes || 0) > 0");

        Assert.Equal("from=2026-03-20&to=2026-03-24", await EvalAsync<string>(Posted));
        AssertQuiet();
    }

    [SkippableFact]
    public async Task A_range_closed_after_one_day_is_that_single_day()
    {
        RequireDemo();
        await OpenEmptyRangeAsync();

        await Day(20).ClickAsync();
        await Page.Locator("#probe input[data-slot='date-picker']").BlurAsync();

        await Page.WaitForFunctionAsync("() => (window.changes || 0) > 0");
        Assert.Equal("from=2026-03-20&to=2026-03-20", await EvalAsync<string>(Posted));
        AssertQuiet();
    }

    [SkippableFact]
    public async Task Resetting_the_form_puts_the_drawn_select_back()
    {
        RequireDemo();
        await MountAsync("<select data-slot='select' name='s'><option value='a'>A</option><option value='b'>B</option></select>");
        await Page.Locator("#probe [data-slot='select-trigger']").ClickAsync();
        await Page.Locator("#probe [data-slot='select-item']").Nth(1).ClickAsync();

        await EvalAsync<object>("() => document.getElementById('probe').reset()");

        await Expect(Page.Locator("#probe [data-slot='select-value']")).ToHaveTextAsync("A");
        AssertQuiet();
    }

    [SkippableFact]
    public async Task A_question_dialog_is_announced_as_an_alert_dialog_named_by_its_question()
    {
        RequireDemo();
        await MountAsync("<button type='button' data-ask='Delete this order?'>Delete</button>");

        await Page.Locator("#probe button").ClickAsync();

        await Expect(Page.GetByRole(AriaRole.Alertdialog, new() { Name = "Delete this order?" })).ToBeVisibleAsync();
        AssertQuiet();
    }

    [SkippableFact]
    public async Task A_collapsed_offcanvas_sidebar_is_out_of_the_tab_order()
    {
        RequireDemo();
        await MountAsync("<div data-slot='sidebar-wrapper' data-state='expanded'>"
            + "<div data-slot='sidebar' data-state='expanded' data-collapsible='' data-mode='offcanvas'><a href='#'>Home</a></div>"
            + "<button type='button' data-sidebar-toggle>Toggle</button></div>");

        await Page.Locator("#probe [data-sidebar-toggle]").ClickAsync();

        Assert.True(await EvalAsync<bool>("() => document.querySelector('#probe [data-slot=sidebar]').inert"));
        AssertQuiet();
    }
}
