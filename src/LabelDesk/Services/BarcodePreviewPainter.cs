using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using LabelDesk.Models;
using ZXing;
using ZXing.Common;

namespace LabelDesk.Services;

/// <summary>Draws a barcode in WPF using the same module geometry as ZPL print.</summary>
public static class BarcodePreviewPainter
{
    public static FrameworkElement Create(
        string rawValue,
        IBarcodeService barcodes,
        LayoutElement element,
        double contentWidthDip,
        double contentHeightDip,
        double canvasHeightDip,
        LabelSize printSize,
        Brush barBrush,
        Brush backgroundBrush,
        Brush textBrush)
    {
        var host = new Grid
        {
            Width = Math.Max(1, contentWidthDip),
            Height = Math.Max(1, contentHeightDip),
            ClipToBounds = true,
            Background = backgroundBrush,
            IsHitTestVisible = false
        };

        var normalized = barcodes.Normalize(rawValue);
        var value = normalized.IsSuccess ? normalized.Value : (rawValue ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            host.Children.Add(new TextBlock
            {
                Text = "barcode",
                Foreground = textBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = Math.Clamp(contentHeightDip * 0.2, 9, 16)
            });
            return host;
        }

        var symbology = barcodes.Detect(value);
        if (symbology == BarcodeSymbology.Unknown)
            symbology = BarcodeSymbology.Code128;

        var labelDots = Math.Max(1, printSize.HeightDots);
        var dotsPerDip = labelDots / Math.Max(1.0, canvasHeightDip);
        var slotWDots = Math.Max(1, (int)Math.Round(contentWidthDip * dotsPerDip));
        var slotHDots = Math.Max(1, (int)Math.Round(contentHeightDip * dotsPerDip));

        var (module, _, barWidthDots, barHeightDots, fitScale) =
            BarcodeGeometry.Measure(symbology, value, slotWDots, slotHDots);

        var drawWidthDots = barWidthDots * fitScale;
        var barWidthDip = drawWidthDots / dotsPerDip;
        var barHeightDip = barHeightDots / dotsPerDip;
        var showHri = element.ShowHumanReadable;
        var hriDip = BarcodeGeometry.HriBand(barHeightDip, showHri);
        var barsDip = Math.Max(4, barHeightDip - hriDip);

        var originXDots = BarcodeGeometry.AlignedOriginX(
            element.Alignment,
            0,
            slotWDots,
            (int)Math.Round(drawWidthDots));
        var originYDots = BarcodeGeometry.AlignedOriginY(
            element.VerticalAlignment,
            0,
            slotHDots,
            (int)Math.Round(barHeightDip * dotsPerDip));
        var originXDip = originXDots / dotsPerDip;
        var originYDip = originYDots / dotsPerDip;

        BitMatrix? matrix = null;
        try
        {
            var format = symbology == BarcodeSymbology.Ean13 ? BarcodeFormat.EAN_13 : BarcodeFormat.CODE_128;
            var writer = new BarcodeWriterGeneric
            {
                Format = format,
                Options = new EncodingOptions
                {
                    Width = 1,
                    Height = 1,
                    Margin = 0,
                    PureBarcode = true
                }
            };
            matrix = writer.Encode(value);
        }
        catch
        {
            // Fall through to placeholder bars.
        }

        var canvas = new Canvas
        {
            Width = barWidthDip,
            Height = barsDip,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };

        if (matrix is null || matrix.Width <= 0)
        {
            canvas.Children.Add(new Rectangle
            {
                Width = barWidthDip,
                Height = barsDip,
                Fill = barBrush,
                Opacity = 0.35
            });
        }
        else
        {
            var moduleDip = Math.Max(0.4, module / dotsPerDip);
            // Stretch modules across measured ZPL width so preview width matches print.
            var scaleX = barWidthDip / Math.Max(1, matrix.Width * moduleDip);
            var drawModule = moduleDip * scaleX;

            for (var x = 0; x < matrix.Width; x++)
            {
                if (!matrix[x, 0])
                    continue;

                var run = 1;
                while (x + run < matrix.Width && matrix[x + run, 0])
                    run++;

                canvas.Children.Add(new Rectangle
                {
                    Width = drawModule * run,
                    Height = barsDip,
                    Fill = barBrush
                });
                Canvas.SetLeft(canvas.Children[^1], x * drawModule);
                Canvas.SetTop(canvas.Children[^1], 0);
                x += run - 1;
            }
        }

        var stack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Width = barWidthDip,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(originXDip, originYDip, 0, 0)
        };
        stack.Children.Add(canvas);

        if (showHri)
        {
            stack.Children.Add(new TextBlock
            {
                Text = value,
                Foreground = textBrush,
                FontSize = BarcodeGeometry.HriFontSize(hriDip),
                FontFamily = new FontFamily("Consolas, Courier New, Segoe UI"),
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 1, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
        }

        host.Children.Add(stack);
        return host;
    }
}
