using AngleSharp.Dom;
using Bunit;
using Unpoly.Blazor.Shadcn.Components;
using Xunit;

namespace Unpoly.Blazor.Shadcn.Tests;

/// <summary>
/// The colour picker's markup half: what it renders for a given stored value, and which of its two
/// inputs a form posts.
/// </summary>
/// <remarks>
/// The half that needs a browser — the swatch and the hex field following each other — lives in
/// the Playwright suite (<c>ColorPickerTests</c>), because bUnit renders markup and does not run
/// the compiler that keeps the two in step.
/// </remarks>
[Trait("Layer", "Form")]
public class ColorPickerTests : BunitContext
{
    IRenderedComponent<ColorPicker> Subject(string? value = null, string? name = null) =>
        Render<ColorPicker>(p =>
        {
            p.Add(c => c.Value, value);
            p.Add(c => c.Name, name);
        });

    IElement Swatch(IRenderedComponent<ColorPicker> page) =>
        page.Find("[data-slot=color-picker-swatch]");

    IElement Hex(IRenderedComponent<ColorPicker> page) =>
        page.Find("[data-slot=color-picker-hex]");

    [Theory]
    [InlineData("#aabbcc", "#aabbcc")]
    [InlineData("#AABBCC", "#aabbcc")]
    [InlineData("#abc", "#aabbcc")]
    [InlineData("aabbcc", "#aabbcc")]
    [InlineData("#FfF", "#ffffff")]
    public void The_swatch_shows_the_stored_colour(string stored, string shown)
    {
        // One rule against several spellings — the colours a caller may have typed being one
        // value, not five behaviours.
        Assert.Equal(shown, Swatch(Subject(stored)).GetAttribute("value"));
    }

    [Fact]
    public void The_hex_field_posts_the_colour_under_the_caller_s_name()
    {
        // The swatch is decoration as far as the form is concerned: two inputs carrying a name
        // would post the same colour twice, and whichever the model binder saw last would win.
        var page = Subject("#aabbcc", "ContactForm.AccentColor");

        Assert.Equal("ContactForm.AccentColor", Hex(page).GetAttribute("name"));
        Assert.Equal("#aabbcc", Hex(page).GetAttribute("value"));
        Assert.False(Swatch(page).HasAttribute("name"));
    }

    [Fact]
    public void A_value_that_is_not_a_colour_is_flagged_not_corrected()
    {
        // Silently rewriting "crimson" to black would save a colour the user never chose, on a row
        // they were editing precisely because it was wrong.
        var page = Subject("crimson");

        Assert.Equal("#000000", Swatch(page).GetAttribute("value"));
        Assert.Equal("crimson", Hex(page).GetAttribute("value"));
        Assert.Equal("true", Hex(page).GetAttribute("aria-invalid"));
    }

    [Fact]
    public void An_empty_value_is_not_an_error()
    {
        // Empty means "no colour set, use the theme's own" — the state every store starts in.
        var hex = Hex(Subject(""));

        Assert.False(hex.HasAttribute("aria-invalid"));
        Assert.Equal("", hex.GetAttribute("value"));
    }

    [Fact]
    public void The_value_belongs_to_the_hex_field_not_the_wrapper()
    {
        // FormLabel For renders <label for>; pointing it at the wrapper would label a div, and the
        // control the user tabs to would go unnamed.
        var page = Render<ColorPicker>(p =>
        {
            p.Add(c => c.Id, "brand-accent");
            p.Add(c => c.Name, "contact.AccentColor");
        });

        Assert.Equal("brand-accent", Hex(page).GetAttribute("id"));
        Assert.False(page.Find("[data-slot=color-picker]").HasAttribute("id"));
    }
}
