namespace LabelDesk.Models;

public sealed class Product
{
    public string Barcode { get; set; } = string.Empty;
    public string TypeId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Dictionary<string, string> Fields { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
