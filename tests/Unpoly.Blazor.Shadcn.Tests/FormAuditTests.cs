using System.Globalization;
using Bunit;
using Unpoly.Blazor.Shadcn.Components;

namespace Unpoly.Blazor.Shadcn.Tests;

/// <summary>What a form control renders for the browser to post, read and dismiss.</summary>
[Trait("Module", "Forms")]
public class FormAuditTests : BunitContext
{
    static T In<T>(string culture, Func<T> render)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try { return render(); }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [Theory]
    [InlineData("min", "0.5")]
    [InlineData("value", "2.5")]
    public void A_slider_writes_numbers_with_a_point_under_a_comma_culture(string attribute, string expected)
    {
        var input = In("vi-VN", () => Render<Slider>(p => p.Add(s => s.Min, 0.5).Add(s => s.Value, 2.5)).Find("input"));

        Assert.Equal(expected, input.GetAttribute(attribute));
    }

    [Fact]
    public void A_progress_bar_announces_a_value_with_a_point_under_a_comma_culture()
    {
        var bar = In("vi-VN", () => Render<Progress>(p => p.Add(s => s.Value, 33.5)).Find("[role=progressbar]"));

        Assert.Equal("33.5", bar.GetAttribute("aria-valuenow"));
    }

    [Fact]
    public void A_sheet_that_is_not_dismissable_says_so_in_the_markup()
    {
        var sheet = Render<Sheet>(p => p.Add(s => s.Id, "s").Add(s => s.Dismissable, false)).Find("dialog");

        Assert.Equal("false", sheet.GetAttribute("data-dismissable"));
    }

    [Fact]
    public void A_drawer_that_is_not_dismissable_says_so_in_the_markup()
    {
        var drawer = Render<Drawer>(p => p.Add(s => s.Id, "d").Add(s => s.Dismissable, false)).Find("dialog");

        Assert.Equal("false", drawer.GetAttribute("data-dismissable"));
    }

    [Fact]
    public void A_dialog_left_at_its_default_does_not_block_Escape()
    {
        var dialog = Render<Dialog>(p => p.Add(s => s.Id, "d")).Find("dialog");

        Assert.False(dialog.HasAttribute("data-dismissable"));
    }

    [Fact]
    public void A_combobox_chip_marks_its_post_as_a_value()
    {
        var chip = Render<ComboboxChip>(p => p.Add(c => c.Value, "a").Add(c => c.Name, "tags"));

        Assert.True(chip.Find("input[type=hidden]").HasAttribute("data-combobox-value"));
    }
}
