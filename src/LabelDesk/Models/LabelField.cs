namespace LabelDesk.Models;

public sealed class LabelField
{
    public string Key { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public LabelFieldRole Role { get; set; } = LabelFieldRole.Product;
    public FieldDataType DataType { get; set; } = FieldDataType.String;
    public bool Required { get; set; }
    public string? DefaultValue { get; set; }
    public int SortOrder { get; set; }
}
