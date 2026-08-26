namespace LabelDesk.Models;

public sealed class LabelSize
{
    public double WidthMm { get; set; } = 100;
    public double HeightMm { get; set; } = 100;
    public int Dpi { get; set; } = 203;

    public int WidthDots => MmToDots(WidthMm, Dpi);
    public int HeightDots => MmToDots(HeightMm, Dpi);

    public static int MmToDots(double mm, int dpi) =>
        (int)Math.Round(mm / 25.4 * dpi);
}
