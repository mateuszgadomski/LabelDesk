namespace LabelDesk.Models;

public static class EnumValues
{
    public static Array FieldRoles { get; } = Enum.GetValues(typeof(LabelFieldRole));
    public static Array FieldDataTypes { get; } = Enum.GetValues(typeof(FieldDataType));
    public static Array TextAlignments { get; } = Enum.GetValues(typeof(LabelTextAlignment));
    public static Array VerticalAlignments { get; } = Enum.GetValues(typeof(LabelVerticalAlignment));
}
