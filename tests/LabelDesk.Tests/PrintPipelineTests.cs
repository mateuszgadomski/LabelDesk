using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Printing;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class PrintPipelineTests
{
    [Fact]
    public void RecentPrintItem_properties_format_correctly()
    {
        var item = new RecentPrintItem
        {
            Barcode = "5901234567890",
            ProductName = "Earl Grey",
            Quantity = 3,
            Status = PrintStatus.Success,
            FieldValues = new Dictionary<string, string> { ["weight"] = "100g" }
        };

        item.QuantityDisplay.Should().Be("3 szt.");
        item.IsSuccess.Should().BeTrue();
        item.IsPrinting.Should().BeFalse();
        item.IsFailed.Should().BeFalse();
        item.CanReprint.Should().BeTrue();
    }

    [Fact]
    public void RecentPrintItem_status_change_fires_property_changed()
    {
        var item = new RecentPrintItem
        {
            Barcode = "5901234567890",
            Status = PrintStatus.Printing
        };

        var changes = new List<string>();
        item.PropertyChanged += (_, e) => changes.Add(e.PropertyName!);

        item.Status = PrintStatus.Failed;
        changes.Should().Contain(nameof(RecentPrintItem.IsPrinting));
        changes.Should().Contain(nameof(RecentPrintItem.IsFailed));
        changes.Should().Contain(nameof(RecentPrintItem.CanReprint));
    }

    [Fact]
    public void WindowsRawPrinterService_GetPrinterStatus_returns_NoPrinter_when_empty()
    {
        var log = new FakeLog();
        var service = new WindowsRawPrinterService(log);

        var status = service.GetPrinterStatus(string.Empty);
        status.IsConfigured.Should().BeFalse();
        status.IsReady.Should().BeFalse();
        status.ErrorKey.Should().Be(ErrorKeys.NoPrinter);
    }

    [Fact]
    public void WindowsRawPrinterService_GetPrinterStatus_returns_PrinterNotFound_for_nonexistent()
    {
        var log = new FakeLog();
        var service = new WindowsRawPrinterService(log);

        var status = service.GetPrinterStatus("NonExistentPrinter_XYZ_123456");
        status.Exists.Should().BeFalse();
        status.IsReady.Should().BeFalse();
        status.ErrorKey.Should().Be(ErrorKeys.PrinterNotFound);
    }

    [Fact]
    public void WindowsRawPrinterService_enumerates_installed_printers()
    {
        var log = new FakeLog();
        var service = new WindowsRawPrinterService(log);

        var printers = service.GetInstalledPrinters();
        printers.Should().NotBeNull();
    }

    [Fact]
    public async Task WindowsRawPrinterService_returns_NoPrinter_when_printer_is_empty()
    {
        var log = new FakeLog();
        var service = new WindowsRawPrinterService(log);

        var result = await service.PrintRawAsync(string.Empty, "^XA^XZ");
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(ErrorKeys.NoPrinter);
    }

    [Fact]
    public async Task WindowsRawPrinterService_returns_PrinterNotFound_for_nonexistent_printer()
    {
        var log = new FakeLog();
        var service = new WindowsRawPrinterService(log);

        var result = await service.PrintRawAsync("NonExistentPrinter_XYZ_123456", "^XA^XZ");
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(ErrorKeys.PrinterNotFound);
    }

    [Fact]
    public void LayoutRow_Clone_preserves_AutoHeight_and_margins()
    {
        var row = new LayoutRow
        {
            Name = "Składniki",
            AutoHeight = true,
            HeightPercent = 25,
            MarginTopPercent = 3,
            MarginBottomPercent = 4,
            DividerTop = true,
            DividerBottom = true,
            DividerThicknessPt = 2.5,
            DividerWidthPercent = 75.0,
            Columns = [new LayoutElement { FieldKey = "composition", FontSizePt = 12 }]
        };

        var clone = row.Clone();
        clone.AutoHeight.Should().BeTrue();
        clone.HeightPercent.Should().Be(25);
        clone.MarginTopPercent.Should().Be(3);
        clone.MarginBottomPercent.Should().Be(4);
        clone.DividerTop.Should().BeTrue();
        clone.DividerBottom.Should().BeTrue();
        clone.DividerThicknessPt.Should().Be(2.5);
        clone.DividerWidthPercent.Should().Be(75.0);
        clone.Name.Should().Be("Składniki");
        clone.Columns.Should().HaveCount(1);
        clone.Columns[0].FieldKey.Should().Be("composition");
    }

    [Fact]
    public void LayoutRow_CalculateAutoHeightPercent_scales_with_multiline_text()
    {
        var row = new LayoutRow
        {
            AutoHeight = true,
            Columns = [new LayoutElement { FieldKey = "composition", FontSizePt = 10 }]
        };

        var singleLineHeight = row.CalculateAutoHeightPercent(50.0, new Dictionary<string, string>
        {
            ["composition"] = "Jedna linijka"
        }, 100.0);

        var multiLineHeight = row.CalculateAutoHeightPercent(50.0, new Dictionary<string, string>
        {
            ["composition"] = "Linijka 1\nLinijka 2\nLinijka 3"
        }, 100.0);

        multiLineHeight.Should().BeGreaterThan(singleLineHeight);
    }

    [Fact]
    public void LayoutRow_CalculateAutoHeightPercent_supports_small_font_word_wrapping()
    {
        var row = new LayoutRow
        {
            AutoHeight = true,
            Columns = [new LayoutElement { FieldKey = "desc", FontSizePt = 8 }]
        };

        var longText = "To jest bardzo długi opis produktu zawierający wiele słów, który na pewno zawinie się do kilku wierszy w wąskiej etykiecie";
        var height = row.CalculateAutoHeightPercent(50.0, new Dictionary<string, string>
        {
            ["desc"] = longText
        }, 50.0);

        height.Should().BeGreaterThan(10.0);
    }

    [Fact]
    public void LayoutRow_CalculateAutoHeightPercent_element_margins_scale_proportionally()
    {
        var rowNoMargin = new LayoutRow
        {
            AutoHeight = true,
            Columns = [new LayoutElement { FieldKey = "name", FontSizePt = 14 }]
        };

        var rowWithMargin = new LayoutRow
        {
            AutoHeight = true,
            Columns = [new LayoutElement { FieldKey = "name", FontSizePt = 14, MarginTopPercent = 5, MarginBottomPercent = 5 }]
        };

        var h1 = rowNoMargin.CalculateAutoHeightPercent(50.0, new Dictionary<string, string> { ["name"] = "Herbata" }, 100.0);
        var h2 = rowWithMargin.CalculateAutoHeightPercent(50.0, new Dictionary<string, string> { ["name"] = "Herbata" }, 100.0);

        // Margin in element should increase row height moderately (not by +10% of total label height)
        (h2 - h1).Should().BeLessThan(5.0);
        h2.Should().BeGreaterThan(h1);
    }

    [Theory]
    [InlineData("ZDesigner ZD420-203dpi ZPL", PrinterEngineType.ZplRaw)]
    [InlineData("Zebra LP2844", PrinterEngineType.ZplRaw)]
    [InlineData("TSC TE200", PrinterEngineType.ZplRaw)]
    [InlineData("Godex G500", PrinterEngineType.ZplRaw)]
    [InlineData("EPSON EcoTank L3250 Series", PrinterEngineType.StandardDocument)]
    [InlineData("HP LaserJet Pro MFP M428fdw", PrinterEngineType.StandardDocument)]
    [InlineData("Canon PIXMA TS8320", PrinterEngineType.StandardDocument)]
    [InlineData("Microsoft Print to PDF", PrinterEngineType.StandardDocument)]
    public void WindowsRawPrinterService_DetectEngine_recognizes_thermal_and_standard_printers(
        string printerName,
        PrinterEngineType expected)
    {
        var log = new FakeLog();
        var service = new WindowsRawPrinterService(log);
        service.DetectEngine(printerName).Should().Be(expected);
    }

    private sealed class FakeLog : IAppLog
    {
        public void Info(string message) { }
        public void Warn(string message) { }
        public void Error(string message, Exception? ex = null) { }
    }
}
