namespace AuthSample.Blazor.Models;

public sealed class KpiBreadcrumbItem
{
    public string Text { get; init; } = "";
    public string? Href { get; init; }
    public bool Disabled { get; init; }
}
