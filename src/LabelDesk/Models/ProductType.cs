namespace LabelDesk.Models;

public sealed class ProductType
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<LabelField> Fields { get; set; } = [];
    public Dictionary<string, string> Constants { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string? LayoutFileName { get; set; } = "layout.json";
}
