namespace Unpoly.Blazor.Shadcn;

/// <summary>What a <c>FormField</c> tells the controls inside it.</summary>
internal sealed record FieldState(bool Invalid, string? DescribedBy);
