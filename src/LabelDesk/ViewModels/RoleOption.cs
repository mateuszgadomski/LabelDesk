using LabelDesk.Models;

namespace LabelDesk.ViewModels;

public sealed record RoleOption(LabelFieldRole Role, string DisplayName)
{
    public override string ToString() => DisplayName;
}
