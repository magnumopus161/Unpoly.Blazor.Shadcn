using Microsoft.Playwright;

namespace Unpoly.Blazor.Shadcn.Behaviour;

/// <summary>
/// What a compiler leaves behind, and what it does when the page around it changes.
/// </summary>
/// <remarks>
/// Each test puts its own markup on a demo page and hands it to <c>up.hello</c>, so it asserts
/// ui.js rather than whichever example happens to be on the page today.
/// </remarks>
[Collection(DemoCollection.Name)]
[Trait("Module", "Overlay")]
public class LifecycleTests(DemoFixture fixture) : DemoPage(fixture)
{
    const string Payload = "<img src=x onerror=\"window.pwned=1\">";

    const string Select =
        "<select data-slot='select' id='probe-select'><option value='a'>A</option><option value='b'>B</option></select>";

    async Task MountAsync(string html)
    {
        await GoAsync("/components/dialog");
        await Page.EvaluateAsync("""
            (html) => {
              const host = document.createElement('div');
              host.id = 'probe';
              host.style.cssText = 'position:fixed;top:0;left:0;z-index:999;background:white';
              host.innerHTML = html;
              document.body.append(host);
              up.hello(host);
            }
            """, html);
    }

    async Task SwapAsync(string html) =>
        await Page.EvaluateAsync("(html) => up.render({ target: '#probe', fragment: `<div id=\"probe\">${html}</div>` })", html);

    async Task OpenOverlayAsync(string html)
    {
        await GoAsync("/components/dialog");
        await Page.EvaluateAsync("(html) => up.layer.open({ content: `<div>${html}</div>`, animation: false }).then(() => null)", html);
        await Page.Locator("up-modal").WaitForAsync();
    }

    async Task HoverChartPointAsync()
    {
        await MountAsync(
            "<div data-slot='chart'><div data-chart-point style='width:80px;height:80px'></div>"
            + "<div data-slot='chart-tooltip' hidden style='position:fixed'></div></div>");
        await Page.EvaluateAsync("""
            (payload) => {
              const point = document.querySelector('#probe [data-chart-point]');
              for (const name of ['chartLabel', 'chartName', 'chartSeries', 'chartValue']) point.dataset[name] = payload;
            }
            """, Payload);
        await Page.Locator("#probe [data-chart-point]").HoverAsync();
    }

    [SkippableFact]
    public async Task A_chart_tooltip_builds_no_element_from_point_data()
    {
        RequireDemo();
        await HoverChartPointAsync();

        Assert.Equal(0, await Page.Locator("#probe [data-slot='chart-tooltip'] img").CountAsync());
        AssertQuiet();
    }

    [SkippableFact]
    public async Task A_chart_tooltip_shows_point_data_as_written()
    {
        RequireDemo();
        await HoverChartPointAsync();

        Assert.Equal(Payload, await Page.Locator("#probe [data-chart-tooltip-label]").TextContentAsync());
        AssertQuiet();
    }

    [SkippableFact]
    public async Task A_select_swapped_away_while_open_gives_the_keyboard_back()
    {
        RequireDemo();
        await MountAsync(Select);
        await Page.Locator("#probe [data-slot='select-trigger']").ClickAsync();

        await SwapAsync("<input id='probe-input'>");
        await Page.Locator("#probe-input").PressSequentiallyAsync("a b");

        Assert.Equal("a b", await Page.Locator("#probe-input").InputValueAsync());
        AssertQuiet();
    }

    [SkippableFact]
    public async Task A_kept_select_is_still_drawn_after_a_swap()
    {
        RequireDemo();
        var kept = Select.Replace("id='probe-select'", "id='probe-select' up-keep");
        await MountAsync(kept);

        await SwapAsync(kept);

        Assert.Equal(1, await Page.Locator("#probe [data-slot='select-trigger']").CountAsync());
        AssertQuiet();
    }

    [SkippableFact]
    public async Task An_instant_link_that_asks_sends_nothing_before_the_answer()
    {
        RequireDemo();
        await MountAsync("<a id='probe-link' href='/probe-delete' up-instant up-target='#probe' data-ask='Sure?'>Delete</a>");
        var sent = 0;
        Page.Request += (_, request) => { if (request.Url.EndsWith("/probe-delete")) sent++; };

        await Page.Locator("#probe-link").ClickAsync();
        await Page.Locator("[data-slot='alert-dialog'][open]").WaitForAsync();

        Assert.Equal(0, sent);
        AssertQuiet();
    }

    [SkippableFact]
    public async Task Escape_in_an_open_popover_leaves_the_overlay_open()
    {
        RequireDemo();
        await OpenOverlayAsync(
            "<button data-slot='popover-trigger' data-target='probe-pop' popovertarget='probe-pop'>Open</button>"
            + "<div id='probe-pop' popover data-slot='popover-content' tabindex='-1'>Panel</div>");
        await Page.Locator("up-modal [data-slot='popover-trigger']").ClickAsync();

        await Page.Keyboard.PressAsync("Escape");
        await Page.WaitForTimeoutAsync(300);

        Assert.Equal(1, await Page.Locator("up-modal").CountAsync());
        AssertQuiet();
    }

    [SkippableFact]
    public async Task Escape_on_the_trigger_of_an_open_popover_leaves_the_overlay_open()
    {
        RequireDemo();
        await OpenOverlayAsync(
            "<button data-slot='popover-trigger' data-target='probe-pop' popovertarget='probe-pop'>Open</button>"
            + "<div id='probe-pop' popover data-slot='popover-content' tabindex='-1'>Panel</div>");
        var trigger = Page.Locator("up-modal [data-slot='popover-trigger']");
        await trigger.ClickAsync();
        await Page.WaitForTimeoutAsync(300);
        await trigger.FocusAsync();

        await Page.Keyboard.PressAsync("Escape");
        await Page.WaitForTimeoutAsync(300);

        Assert.Equal(1, await Page.Locator("up-modal").CountAsync());
        AssertQuiet();
    }

    [SkippableFact]
    public async Task A_toast_emitted_as_an_Unpoly_event_is_a_success_toast()
    {
        RequireDemo();
        await GoAsync("/components/dialog");

        await Page.EvaluateAsync("() => { up.emit('sonner:toast', { text: 'Saved' }) }");

        var toast = Page.Locator("[data-slot='sonner-toast']");
        await toast.WaitForAsync();
        Assert.Equal("success", await toast.GetAttributeAsync("data-type"));
        AssertQuiet();
    }
}
