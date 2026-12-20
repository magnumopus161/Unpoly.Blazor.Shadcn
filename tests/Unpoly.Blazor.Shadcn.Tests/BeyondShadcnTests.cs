using Bunit;
using Unpoly.Blazor.Shadcn.Components;

namespace Unpoly.Blazor.Shadcn.Tests;

[Trait("Layer", "BeyondShadcn")]
public class BeyondShadcnTests : BunitContext
{
    // ---- PageHeader ------------------------------------------------------------------------

    [Fact]
    public void PageHeader_renders_its_title_as_the_page_heading()
    {
        var heading = Render<PageHeader>(p => p.Add(x => x.Title, "Settings"))
            .Find("[data-slot=page-header-title]");

        Assert.Equal("H1", heading.TagName);
        Assert.Equal("Settings", heading.TextContent);
    }

    [Fact]
    public void PageHeader_marks_sticky_state()
    {
        var header = Render<PageHeader>(p => p
                .Add(x => x.Title, "Orders")
                .Add(x => x.Sticky, true))
            .Find("[data-slot=page-header]");

        Assert.Equal("true", header.GetAttribute("data-sticky"));
    }

    [Fact]
    public void PageHeader_renders_description_when_provided()
    {
        var desc = Render<PageHeader>(p => p
                .Add(x => x.Title, "Orders")
                .Add(x => x.Description, "Manage recent orders."))
            .Find("[data-slot=page-header-description]");

        Assert.Equal("Manage recent orders.", desc.TextContent);
    }

    // ---- StatCard --------------------------------------------------------------------------

    [Fact]
    public void StatCard_renders_a_link_when_href_is_provided()
    {
        var card = Render<StatCard>(p => p
                .Add(x => x.Label, "Orders")
                .Add(x => x.Value, "42")
                .Add(x => x.Href, "/orders"))
            .Find("[data-slot=stat-card]");

        Assert.Equal("A", card.TagName);
        Assert.Equal("/orders", card.GetAttribute("href"));
    }

    [Theory]
    [InlineData("positive", "text-emerald-700")]
    [InlineData("negative", "text-destructive")]
    [InlineData("neutral", "text-muted-foreground")]
    public void StatCard_applies_the_requested_delta_tone(string tone, string expectedClass)
    {
        var delta = Render<StatCard>(p => p
                .Add(x => x.Label, "Revenue")
                .Add(x => x.Value, "$100")
                .Add(x => x.Delta, "+5%")
                .Add(x => x.DeltaTone, tone))
            .Find("[data-slot=stat-card-delta]");

        Assert.Contains(expectedClass, delta.ClassList);
    }

    // ---- SettingSection & SettingRow -------------------------------------------------------

    [Fact]
    public void SettingSection_links_its_region_to_its_heading_when_id_is_set()
    {
        var section = Render<SettingSection>(p => p
                .Add(x => x.Id, "payments")
                .Add(x => x.Title, "Payments"))
            .Find("[data-slot=setting-section]");

        var headingId = section.GetAttribute("aria-labelledby");
        Assert.Equal("payments-heading", headingId);
        Assert.Equal("Payments", section.QuerySelector($"#{headingId}")?.TextContent);
    }

    [Fact]
    public void SettingRow_associates_its_label_with_the_control_id()
    {
        var label = Render<SettingRow>(p => p
                .Add(x => x.Title, "Enable COD")
                .Add(x => x.For, "cod-enabled"))
            .Find("label");

        Assert.Equal("cod-enabled", label.GetAttribute("for"));
    }

    [Fact]
    public void SettingRow_exposes_disabled_state_in_the_dom()
    {
        var row = Render<SettingRow>(p => p
                .Add(x => x.Title, "Gateway key")
                .Add(x => x.Disabled, true))
            .Find("[data-slot=setting-row]");

        Assert.Equal("true", row.GetAttribute("data-disabled"));
    }

    // ---- QuantityInput ---------------------------------------------------------------------

    [Fact]
    public void QuantityInput_renders_non_submitting_step_buttons_with_labels()
    {
        var cut = Render<QuantityInput>(p => p
            .Add(x => x.Name, "qty")
            .Add(x => x.Value, 2)
            .Add(x => x.Min, 1)
            .Add(x => x.Max, 5));

        var minus = cut.Find("[data-qty-minus]");
        var plus = cut.Find("[data-qty-plus]");
        Assert.Equal("button", minus.GetAttribute("type"));
        Assert.Equal("button", plus.GetAttribute("type"));
        Assert.False(string.IsNullOrWhiteSpace(minus.GetAttribute("aria-label")));
        Assert.False(string.IsNullOrWhiteSpace(plus.GetAttribute("aria-label")));
    }

    [Fact]
    public void QuantityInput_disables_decrement_at_minimum()
    {
        var minus = Render<QuantityInput>(p => p
                .Add(x => x.Value, 1)
                .Add(x => x.Min, 1))
            .Find("[data-qty-minus]");

        Assert.True(minus.HasAttribute("disabled"));
    }

    [Fact]
    public void QuantityInput_disables_increment_at_maximum()
    {
        var plus = Render<QuantityInput>(p => p
                .Add(x => x.Value, 5)
                .Add(x => x.Max, 5))
            .Find("[data-qty-plus]");

        Assert.True(plus.HasAttribute("disabled"));
    }

    [Fact]
    public void QuantityInput_renders_native_number_input_bounds_for_js_off_submission()
    {
        var input = Render<QuantityInput>(p => p
                .Add(x => x.Name, "quantity")
                .Add(x => x.Value, 4)
                .Add(x => x.Min, 2)
                .Add(x => x.Max, 10)
                .Add(x => x.Step, 2))
            .Find("input");

        Assert.Equal("number", input.GetAttribute("type"));
        Assert.Equal("quantity", input.GetAttribute("name"));
        Assert.Equal("4", input.GetAttribute("value"));
        Assert.Equal("2", input.GetAttribute("min"));
        Assert.Equal("10", input.GetAttribute("max"));
        Assert.Equal("2", input.GetAttribute("step"));
    }

    // ---- RadioCard -------------------------------------------------------------------------

    [Theory]
    [InlineData(false, "radio")]
    [InlineData(true, "checkbox")]
    public void RadioCard_switches_input_type_for_single_or_multiple_selection(bool multiple, string expectedType)
    {
        var input = Render<RadioCard>(p => p
                .Add(x => x.Name, "shipping")
                .Add(x => x.Value, "express")
                .Add(x => x.Multiple, multiple))
            .Find("input");

        Assert.Equal(expectedType, input.GetAttribute("type"));
        Assert.Equal("shipping", input.GetAttribute("name"));
        Assert.Equal("express", input.GetAttribute("value"));
    }

    // ---- DescriptionList & DescriptionItem -------------------------------------------------

    [Fact]
    public void DescriptionList_renders_semantic_dl_dt_dd_elements()
    {
        var cut = Render<DescriptionList>(p => p
            .Add(x => x.Orientation, "horizontal")
            .AddChildContent<DescriptionItem>(i => i
                .Add(x => x.Term, "Code")
                .Add(x => x.Value, "ORD-1")
                .Add(x => x.Mono, true)));

        Assert.Equal("DL", cut.Find("[data-slot=description-list]").TagName);
        Assert.Equal("DT", cut.Find("[data-slot=description-term]").TagName);
        var value = cut.Find("[data-slot=description-value]");
        Assert.Equal("DD", value.TagName);
        Assert.Contains("font-mono", value.ClassList);
    }

    // ---- CopyButton ------------------------------------------------------------------------

    [Fact]
    public void CopyButton_never_submits_and_stores_its_copy_payload()
    {
        var button = Render<CopyButton>(p => p
                .Add(x => x.Value, "1234-5678")
                .Add(x => x.AriaLabel, "Copy account number"))
            .Find("[data-slot=copy-button]");

        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Equal("1234-5678", button.GetAttribute("data-copy-value"));
        Assert.Equal("Copy account number", button.GetAttribute("aria-label"));
    }

    // ---- StatusBadge -----------------------------------------------------------------------

    [Theory]
    [InlineData("neutral", "bg-muted")]
    [InlineData("info", "bg-blue-50")]
    [InlineData("success", "bg-emerald-50")]
    [InlineData("warning", "bg-amber-50")]
    [InlineData("danger", "text-destructive")]
    public void StatusBadge_applies_the_requested_semantic_tone(string tone, string expectedClass)
    {
        var badge = Render<StatusBadge>(p => p
                .Add(x => x.Tone, tone)
                .AddChildContent("State"))
            .Find("[data-slot=status-badge]");

        Assert.Equal(tone, badge.GetAttribute("data-tone"));
        Assert.Contains(expectedClass, badge.ClassList);
    }

    [Fact]
    public void StatusBadge_omits_its_dot_when_disabled()
    {
        var cut = Render<StatusBadge>(p => p
            .Add(x => x.Dot, false)
            .AddChildContent("Plain"));

        Assert.Empty(cut.FindAll("[data-slot=status-badge-dot]"));
    }

    // ---- EmptyState ------------------------------------------------------------------------

    [Fact]
    public void EmptyState_composes_title_description_and_action_slots()
    {
        var cut = Render<EmptyState>(p => p
            .Add(x => x.IconName, "inbox")
            .Add(x => x.Title, "Nothing here")
            .Add(x => x.Description, "Try another filter.")
            .Add(x => x.PrimaryAction, b => b.AddContent(0, "Reset")));

        Assert.Equal("Nothing here", cut.Find("[data-slot=empty-title]").TextContent);
        Assert.Equal("Try another filter.", cut.Find("[data-slot=empty-description]").TextContent);
        Assert.Equal("Reset", cut.Find("[data-slot=empty-content]").TextContent.Trim());
    }

    // ---- Banner ----------------------------------------------------------------------------

    [Theory]
    [InlineData("default", "status")]
    [InlineData("info", "status")]
    [InlineData("warning", "status")]
    [InlineData("destructive", "alert")]
    public void Banner_uses_the_right_live_region_role(string variant, string expectedRole)
    {
        var banner = Render<Banner>(p => p
                .Add(x => x.Variant, variant)
                .AddChildContent("Notice"))
            .Find("[data-slot=banner]");

        Assert.Equal(expectedRole, banner.GetAttribute("role"));
    }

    [Fact]
    public void Banner_renders_a_dismiss_button_only_when_dismiss_key_is_set()
    {
        var without = Render<Banner>(p => p.AddChildContent("Stay"));
        var with = Render<Banner>(p => p
            .Add(x => x.DismissKey, "promo-1")
            .AddChildContent("Close me"));

        Assert.Empty(without.FindAll("[data-banner-dismiss]"));
        Assert.Single(with.FindAll("[data-banner-dismiss]"));
    }

    // ---- StickyActionBar -------------------------------------------------------------------

    [Fact]
    public void StickyActionBar_exposes_a_labelled_region()
    {
        var bar = Render<StickyActionBar>(p => p
                .Add(x => x.AriaLabel, "Product actions")
                .AddChildContent("Save"))
            .Find("[data-slot=sticky-action-bar]");

        Assert.Equal("region", bar.GetAttribute("role"));
        Assert.Equal("Product actions", bar.GetAttribute("aria-label"));
    }

    // ---- Rating ----------------------------------------------------------------------------

    [Fact]
    public void Read_only_rating_exposes_an_accessible_summary_and_count()
    {
        var cut = Render<Rating>(p => p
            .Add(x => x.Value, 4)
            .Add(x => x.Max, 5)
            .Add(x => x.Count, 12));

        var root = cut.Find("[data-slot=rating]");
        Assert.Equal("img", root.GetAttribute("role"));
        Assert.Equal("4 out of 5 stars, 12 reviews", root.GetAttribute("aria-label"));
        Assert.Equal("(12)", cut.Find("[data-slot=rating-count]").TextContent);
    }

    [Fact]
    public void Interactive_rating_renders_a_fieldset_of_native_radios()
    {
        var cut = Render<Rating>(p => p
            .Add(x => x.Interactive, true)
            .Add(x => x.Name, "stars")
            .Add(x => x.Value, 3)
            .Add(x => x.Max, 5));

        Assert.Equal("FIELDSET", cut.Find("[data-slot=rating]").TagName);
        var radios = cut.FindAll("input[type=radio][name=stars]");
        Assert.Equal(5, radios.Count);
        Assert.Equal("3", radios.Single(r => r.HasAttribute("checked")).GetAttribute("value"));
    }

    // ---- Bug fixes -------------------------------------------------------------------------

    [Fact]
    public void TimelineItem_always_emits_a_connector_hidden_on_the_last_item_by_css()
    {
        var cut = Render<Timeline>(p => p
            .AddChildContent<TimelineItem>(i => i
                .Add(x => x.Title, "Placed")
                .Add(x => x.Time, "Jan 1")));

        var connector = cut.Find("[data-slot=timeline-connector]");
        Assert.Contains("group-last/timeline-item:hidden", connector.ClassList);
    }

    [Fact]
    public void TimelineItem_emits_datetime_attribute_on_time_element()
    {
        var cut = Render<Timeline>(p => p
            .AddChildContent<TimelineItem>(i => i
                .Add(x => x.Title, "Placed")
                .Add(x => x.Time, "Jan 1")
                .Add(x => x.DateTime, "2025-01-01")));

        Assert.Equal("2025-01-01", cut.Find("time").GetAttribute("datetime"));
    }

    [Fact]
    public void Select_includes_fallback_control_styling_classes()
    {
        var select = Render<Select>(p => p
                .AddChildContent("<option value=\"a\">A</option>"))
            .Find("select");

        Assert.Contains("h-control", select.ClassList);
        Assert.Contains("border-input", select.ClassList);
        Assert.Contains("rounded-md", select.ClassList);
    }

    [Fact]
    public void Breadcrumb_allows_overriding_aria_label()
    {
        var nav = Render<Breadcrumb>(p => p.Add(x => x.AriaLabel, "Đường dẫn"))
            .Find("nav");

        Assert.Equal("Đường dẫn", nav.GetAttribute("aria-label"));
    }

    [Fact]
    public void Pagination_allows_overriding_aria_label()
    {
        var nav = Render<Pagination>(p => p.Add(x => x.AriaLabel, "Phân trang"))
            .Find("nav");

        Assert.Equal("Phân trang", nav.GetAttribute("aria-label"));
    }

    [Fact]
    public void StepsItem_renders_a_real_link_when_href_is_set()
    {
        var cut = Render<Steps>(p => p
            .Add(x => x.CurrentStep, 0)
            .AddChildContent<StepsItem>(i => i
                .Add(x => x.Title, "Shipping")
                .Add(x => x.Href, "/checkout/shipping")));

        var item = cut.Find("[data-slot=steps-item]");
        Assert.Equal("A", item.TagName);
        Assert.Equal("/checkout/shipping", item.GetAttribute("href"));
    }

    [Fact]
    public void StepsItem_emits_a_connector_hidden_on_the_last_item_by_css()
    {
        var cut = Render<Steps>(p => p
            .Add(x => x.CurrentStep, 0)
            .AddChildContent<StepsItem>(i => i.Add(x => x.Title, "Shipping")));

        Assert.Contains("group-last/steps-item:hidden", cut.Find("[data-slot=steps-connector]").ClassList);
    }
}
