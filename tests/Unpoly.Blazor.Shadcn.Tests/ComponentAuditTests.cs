using Bunit;
using Microsoft.AspNetCore.Components;
using Unpoly.Blazor.Shadcn.Components;

namespace Unpoly.Blazor.Shadcn.Tests;

/// <summary>Attributes, ids and sides that an audit found landing in the wrong place.</summary>
[Trait("Module", "Forms")]
public class ComponentAuditTests : BunitContext
{
    [Fact]
    public void A_toggle_puts_required_on_its_input()
    {
        var toggle = Render<Toggle>(p => p.AddUnmatched("required", true));

        Assert.True(toggle.Find("input").HasAttribute("required"));
    }

    [Fact]
    public void A_toggle_group_item_puts_its_id_on_the_input()
    {
        var item = Render<ToggleGroupItem>(p => p.AddUnmatched("id", "bold"));

        Assert.Equal("bold", item.Find("input").Id);
    }

    [Fact]
    public void A_single_choice_toggle_item_has_no_aria_pressed()
    {
        var item = Render<ToggleGroupItem>();

        Assert.False(item.Find("input").HasAttribute("aria-pressed"));
    }

    [Fact]
    public void A_toggle_group_keeps_its_gap_beside_a_given_style()
    {
        var group = Render<ToggleGroup>(p => p.AddUnmatched("style", "color: red"));

        Assert.Equal("--gap: 0; color: red", group.Find("div").GetAttribute("style"));
    }

    [Theory]
    [InlineData("b", true)]
    [InlineData("a", false)]
    public void A_select_given_a_value_without_binding_selects_that_option(string value, bool selected)
    {
        var select = Render<Select>(p => p.Add(s => s.Value, "b").AddChildContent<SelectItem>(i => i.Add(x => x.Value, value)));

        Assert.Equal(selected, select.Find("option").HasAttribute("selected"));
    }

    [Fact]
    public void A_disabled_link_button_cannot_be_followed()
    {
        var link = Render<Button>(p => p.Add(b => b.Href, "/next").AddUnmatched("disabled", true)).Find("a");

        Assert.False(link.HasAttribute("href"));
    }

    [Fact]
    public void A_hover_card_writes_its_side_offset()
    {
        var card = Render<HoverCardContent>(p => p.Add(c => c.Id, "c").Add(c => c.SideOffset, 12));

        Assert.Equal("12", card.Find("div").GetAttribute("data-side-offset"));
    }

    [Theory]
    [InlineData("left", "left-0")]
    [InlineData("right", "right-0")]
    public void A_sheet_side_is_physical(string side, string pinned)
    {
        var sheet = Render<Sheet>(p => p.Add(s => s.Id, "s").Add(s => s.Side, side));

        Assert.Contains(pinned, sheet.Find("[data-slot=sheet-content]").ClassList);
    }

    [Fact]
    public void A_required_upload_with_a_stored_file_does_not_block_the_form()
    {
        var upload = Render<FileUpload>(p => p.Add(u => u.Name, "n").Add(u => u.Action, "/u")
            .Add(u => u.Value, "/a.png").Add(u => u.Required, true));

        Assert.False(upload.Find("input[type=file]").HasAttribute("required"));
    }

    [Fact]
    public void Two_unnamed_calendars_keep_separate_months()
    {
        var first = Render<Calendar>().Find("[data-slot=calendar]").Id;
        var second = Render<Calendar>().Find("[data-slot=calendar]").Id;

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void A_file_input_without_an_id_gets_the_same_one_on_the_next_render()
    {
        static string IdOfAFreshRender()
        {
            using var context = new BunitContext();
            return context.Render<FileInput>().Find("input[type=file]").Id!;
        }

        Assert.Equal(IdOfAFreshRender(), IdOfAFreshRender());
    }
}
