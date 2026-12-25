using Bunit;
using Unpoly.Blazor.Shadcn.Components;

namespace Unpoly.Blazor.Shadcn.Tests;

public class DatePickerRangeTests : BunitContext
{
    [Fact]
    public void A_range_picker_tells_the_script_where_the_last_day_goes()
    {
        var input = Render<DatePicker>(p => p
            .Add(d => d.Range, true)
            .Add(d => d.Name, "from")
            .Add(d => d.EndName, "to")
            .Add(d => d.EndValue, "2026-03-12")).Find("input");

        Assert.True(input.HasAttribute("data-range"));
        Assert.Equal("to", input.GetAttribute("data-end-name"));
        Assert.Equal("2026-03-12", input.GetAttribute("data-end-value"));
    }

    [Fact]
    public void A_single_date_picker_carries_no_range_attributes()
    {
        var input = Render<DatePicker>(p => p.Add(d => d.Name, "day").Add(d => d.EndName, "to")).Find("input");

        Assert.False(input.HasAttribute("data-range"));
        Assert.False(input.HasAttribute("data-end-name"));
    }
}
