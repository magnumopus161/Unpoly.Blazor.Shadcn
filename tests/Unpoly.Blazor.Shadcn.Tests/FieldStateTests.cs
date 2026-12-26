using Bunit;
using Microsoft.AspNetCore.Components;
using Unpoly.Blazor.Shadcn.Components;

namespace Unpoly.Blazor.Shadcn.Tests;

/// <summary>A failed field marks its control on the server, so it works with scripting off.</summary>
[Trait("Module", "Forms")]
public class FieldStateTests : BunitContext
{
    static RenderFragment Component<T>(params (string Name, object Value)[] attributes) where T : IComponent => b =>
    {
        b.OpenComponent<T>(0);
        foreach (var (name, value) in attributes) b.AddComponentParameter(1, name, value);
        b.CloseComponent();
    };

    IRenderedComponent<FormField> Field(RenderFragment control, string? message = null, string? description = null) =>
        Render<FormField>(p => p.Add(f => f.For, "email").Add(f => f.Message, message)
            .Add(f => f.Description, description).Add(f => f.ChildContent, control));

    [Theory]
    [InlineData(typeof(Input))]
    [InlineData(typeof(Textarea))]
    [InlineData(typeof(NativeSelect))]
    [InlineData(typeof(Select))]
    [InlineData(typeof(Checkbox))]
    [InlineData(typeof(Switch))]
    [InlineData(typeof(RadioGroupItem))]
    [InlineData(typeof(DatePicker))]
    [InlineData(typeof(Slider))]
    [InlineData(typeof(QuantityInput))]
    [InlineData(typeof(InputOtpSlot))]
    [InlineData(typeof(InputGroupControl))]
    [InlineData(typeof(ComboboxInput))]
    [InlineData(typeof(ComboboxChipInput))]
    [InlineData(typeof(FileUpload))]
    [InlineData(typeof(FileInput))]
    public void A_control_in_a_failed_field_is_marked_invalid(Type control)
    {
        var field = Field(b => { b.OpenComponent(0, control); b.CloseComponent(); }, message: "Sai");

        Assert.NotEmpty(field.FindAll("input[aria-invalid=true], textarea[aria-invalid=true], select[aria-invalid=true]"));
    }

    [Fact]
    public void A_control_in_a_failed_field_is_described_by_the_message()
    {
        var field = Field(Component<Input>(), message: "Sai");

        Assert.Equal("email-error", field.Find("input").GetAttribute("aria-describedby"));
    }

    [Fact]
    public void The_message_carries_the_id_the_control_points_at()
    {
        var field = Field(Component<Input>(), message: "Sai");

        Assert.Equal("email-error", field.Find("[data-slot=form-message]").Id);
    }

    [Fact]
    public void A_control_in_a_valid_field_is_described_by_the_description()
    {
        var field = Field(Component<Input>(), description: "Gợi ý");

        Assert.Equal("email-description", field.Find("input").GetAttribute("aria-describedby"));
    }

    [Fact]
    public void A_control_in_a_valid_field_is_not_marked_invalid()
    {
        var field = Field(Component<Input>(), description: "Gợi ý");

        Assert.False(field.Find("input").HasAttribute("aria-invalid"));
    }

    [Fact]
    public void A_hand_written_aria_invalid_wins()
    {
        var field = Field(Component<Input>(("aria-invalid", "false")), message: "Sai");

        Assert.Equal("false", field.Find("input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void A_hand_written_description_is_kept_before_the_message()
    {
        var field = Field(Component<Input>(("aria-describedby", "help")), message: "Sai");

        Assert.Equal("help email-error", field.Find("input").GetAttribute("aria-describedby"));
    }

    [Fact]
    public void An_invalid_Field_marks_its_control()
    {
        var field = Render<Field>(p => p.Add(f => f.Invalid, true).Add(f => f.ChildContent, Component<Input>()));

        Assert.Equal("true", field.Find("input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void A_valid_Field_inside_a_failed_field_keeps_the_mark()
    {
        var field = Field(Component<Field>(("ChildContent", Component<Input>())), message: "Sai");

        Assert.Equal("true", field.Find("input").GetAttribute("aria-invalid"));
    }
}
