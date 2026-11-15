using Microsoft.Playwright;

namespace Unpoly.Blazor.Shadcn.Behaviour;

/// <summary>
/// The half of the colour picker that only a browser can answer: the swatch and the hex field are
/// two inputs holding one value, and the compiler is what keeps them from disagreeing.
/// </summary>
/// <remarks>
/// The markup half — what a stored value renders as, which input carries the name, what a value
/// that never parses looks like on arrival — is in bUnit, in <c>ColorPickerTests</c>. Duplicating
/// it here would mean two places to update and one of them stale.
/// </remarks>
[Collection(DemoCollection.Name)]
[Trait("Module", "Forms")]
public class ColorPickerTests(DemoFixture fixture) : DemoPage(fixture)
{
    const string Hex = "[data-slot=color-picker-hex]";
    const string Swatch = "[data-slot=color-picker-swatch]";

    async Task<ILocator> BrandAsync()
    {
        RequireDemo();
        await GoAsync("/components/color-picker");
        return await ShowAsync("preview-color-picker-brand");
    }

    [SkippableFact]
    public async Task The_hex_field_follows_the_swatch()
    {
        var box = await BrandAsync();

        // A programmatic value assignment fires no event of its own, exactly as the OS colour
        // panel's does not — the compiler listens for input, so the test sends input.
        await box.Locator(Swatch).EvaluateAsync(
            "el => { el.value = '#00ff00'; el.dispatchEvent(new Event('input', { bubbles: true })); }");

        Assert.Equal("#00ff00", await box.Locator(Hex).InputValueAsync());
    }

    [SkippableFact]
    public async Task The_swatch_follows_the_hex_field()
    {
        var box = await BrandAsync();

        await box.Locator(Hex).FillAsync("#0f0");
        await box.Locator(Hex).BlurAsync();

        Assert.Equal("#00ff00", await box.Locator(Swatch).InputValueAsync());
    }

    [SkippableFact]
    public async Task A_short_hex_is_committed_in_its_full_form()
    {
        // What sits in the input is what the form posts. "0f0" would reach a stylesheet as an
        // invalid custom property, and "#0f0" is a colour CSS accepts but the server would then
        // have to expand on every read.
        var box = await BrandAsync();

        await box.Locator(Hex).FillAsync("0f0");
        await box.Locator(Hex).BlurAsync();

        Assert.Equal("#00ff00", await box.Locator(Hex).InputValueAsync());
    }

    [SkippableFact]
    public async Task A_word_that_is_not_a_colour_is_flagged_while_it_is_being_typed()
    {
        // Live, not on submit: the field is the only place the mistake is visible, and by the time
        // the form posts the user has moved on to the next row.
        var box = await BrandAsync();

        await box.Locator(Hex).FillAsync("crimson");

        Assert.Equal("true", await box.Locator(Hex).GetAttributeAsync("aria-invalid"));
        Assert.Equal("#000000", await box.Locator(Swatch).InputValueAsync());

        await box.Locator(Hex).FillAsync("#b91c1c");

        Assert.Null(await box.Locator(Hex).GetAttributeAsync("aria-invalid"));
    }

    [SkippableFact]
    public async Task The_form_posts_the_hex_field_and_not_the_swatch()
    {
        // The demo echoes every posted field. One name on two inputs would post the colour twice
        // and let the binder pick the last one — which is the swatch's normalised #rrggbb, so the
        // bug would look like a working form until someone typed a shorthand.
        var box = await BrandAsync();

        await box.Locator("button[type=submit]").ClickAsync();
        await Page.WaitForFunctionAsync(
            "() => document.querySelector('#preview-color-picker-brand')?.textContent?.includes('brand.accent')");

        var echoed = await Page.Locator("#preview-color-picker-brand").InnerTextAsync();

        Assert.Contains("brand.accent=#b91c1c", echoed);
        AssertQuiet();
    }
}
