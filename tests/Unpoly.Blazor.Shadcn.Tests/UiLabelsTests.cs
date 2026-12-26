using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Unpoly.Blazor.Shadcn.Components;

namespace Unpoly.Blazor.Shadcn.Tests;

/// <summary>The words components say on their own, set once per app.</summary>
[Trait("Module", "Forms")]
public class UiLabelsTests : BunitContext
{
    string CloseText(string? label = null) =>
        Render<Dialog>(p =>
        {
            p.Add(d => d.Id, "d");
            if (label is not null) p.Add(d => d.CloseLabel, label);
        }).Find("[data-slot=dialog-content] .sr-only").TextContent;

    [Fact]
    public void An_app_that_registers_nothing_gets_English() => Assert.Equal("Close", CloseText());

    [Fact]
    public void Registered_labels_replace_the_English_ones()
    {
        Services.AddSingleton(UiLabels.Vietnamese);

        Assert.Equal("Đóng", CloseText());
    }

    [Fact]
    public void A_label_written_at_the_call_site_wins()
    {
        Services.AddSingleton(UiLabels.Vietnamese);

        Assert.Equal("Thoát", CloseText("Thoát"));
    }

    [Fact]
    public void A_landmark_name_follows_the_registered_labels()
    {
        Services.AddSingleton(UiLabels.Vietnamese);

        var nav = Render<Breadcrumb>().Find("nav");

        Assert.Equal("Đường dẫn", nav.GetAttribute("aria-label"));
    }

    [Fact]
    public void The_Vietnamese_labels_leave_no_English_default_behind()
    {
        string[] same = [nameof(UiLabels.Menu), nameof(UiLabels.TableOfContents)];

        var untranslated = typeof(UiLabels).GetProperties()
            .Where(p => p.PropertyType == typeof(string) && !same.Contains(p.Name))
            .Where(p => Equals(p.GetValue(new UiLabels()), p.GetValue(UiLabels.Vietnamese)))
            .Select(p => p.Name);

        Assert.Empty(untranslated);
    }

    [Fact]
    public void A_combobox_box_takes_its_own_accessible_name()
    {
        var box = Render<ComboboxInput>(p => p.Add(c => c.AriaLabel, "Tìm phường"));

        Assert.Equal("Tìm phường", box.Find("input").GetAttribute("aria-label"));
    }

    [Fact]
    public void A_code_field_has_a_plain_input_to_post_when_scripting_is_off()
    {
        var otp = Render<InputOtp>(p => p.Add(c => c.Name, "code"));

        Assert.Equal("code", otp.Find("noscript input").GetAttribute("name"));
    }

    [Fact]
    public void The_joined_code_field_posts_nothing_until_script_enables_it()
    {
        var otp = Render<InputOtp>(p => p.Add(c => c.Name, "code"));

        Assert.True(otp.Find("input[data-otp-value]").HasAttribute("disabled"));
    }
}
