using FluentAssertions;
using LabelDesk.Models;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class LabelRendererTests
{
    private readonly LabelRenderer _sut = new(new BarcodeService());

    [Fact]
    public void FontCatalog_maps_legacy_zebra_ids_to_windows_families()
    {
        LabelFontCatalog.NormalizeId("0").Should().Be("Segoe UI");
        LabelFontCatalog.NormalizeId("D").Should().Be("Arial");
        LabelFontCatalog.Resolve("Arial").PreviewFamily.Should().Be("Arial");
        LabelFontCatalog.Resolve("Arial").ZplLetter.Should().Be("0");
    }

    [Fact]
    public void BarcodeGeometry_matches_legacy_ean13_module_math()
    {
        var (module, count, width, height, fit) =
            BarcodeGeometry.Measure(BarcodeSymbology.Ean13, "5901234567893", slotWidthDots: 400, slotHeightDots: 80);
        count.Should().Be(95);
        module.Should().Be(Math.Min(400 / 95, 6));
        width.Should().Be(module * 95);
        width.Should().BeLessThanOrEqualTo(400);
        height.Should().Be(80);
        fit.Should().Be(1.0);
    }

    [Fact]
    public void BarcodeGeometry_HriFontSize_is_readable_and_scales_with_band()
    {
        BarcodeGeometry.HriBand(40, showHri: false).Should().Be(0);
        var band = BarcodeGeometry.HriBand(100, showHri: true);
        band.Should().BeApproximately(28, 0.01);
        var font = BarcodeGeometry.HriFontSize(band);
        font.Should().BeGreaterThan(18);
        font.Should().BeLessThanOrEqualTo(40);
        BarcodeGeometry.HriFontSize(BarcodeGeometry.HriBand(200, true)).Should().BeGreaterThan(font);
    }


    [Fact]
    public void BarcodeGeometry_scales_down_when_slot_narrows_from_side_margins()
    {
        var wide = BarcodeGeometry.Measure(BarcodeSymbology.Ean13, "5901234567893", 400, 80);
        var narrow = BarcodeGeometry.Measure(BarcodeSymbology.Ean13, "5901234567893", 120, 80);

        narrow.Module.Should().BeLessThan(wide.Module);
        narrow.BarWidth.Should().BeLessThanOrEqualTo(120);
        narrow.FitScale.Should().Be(1.0);
    }

    [Fact]
    public void Render_includes_size_quantity_and_field_values()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            Elements =
            [
                new LayoutElement
                {
                    Kind = LayoutElementKind.Text,
                    FieldKey = "name",
                    XMm = 10,
                    YMm = 10,
                    WidthMm = 80,
                    HeightMm = 10,
                    FontSizePt = 20
                },
                new LayoutElement
                {
                    Kind = LayoutElementKind.Barcode,
                    FieldKey = "barcode",
                    XMm = 20,
                    YMm = 40,
                    WidthMm = 60,
                    HeightMm = 30
                }
            ]
        };

        var values = new Dictionary<string, string>
        {
            ["name"] = "Earl Grey",
            ["barcode"] = "5901234567893"
        };

        var zpl = _sut.Render(layout, values, new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 }, quantity: 2);

        zpl.Should().Contain("^XA");
        zpl.Should().Contain("^PW");
        zpl.Should().Contain("^LL");
        zpl.Should().Contain("^PQ2");
        zpl.Should().Contain("Earl Grey");
        zpl.Should().Contain("5901234567893");
        zpl.Should().Contain("^BE");
        zpl.Should().Contain("^XZ");
    }

    [Fact]
    public void Render_ean13_hri_does_not_duplicate_digits()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            Elements =
            [
                new LayoutElement
                {
                    Kind = LayoutElementKind.Barcode,
                    FieldKey = "barcode",
                    XMm = 15,
                    YMm = 65,
                    WidthMm = 70,
                    HeightMm = 28,
                    ShowHumanReadable = true
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["barcode"] = "5901234567893" },
            new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 });

        zpl.Should().Contain("^BEN");
        zpl.Should().Contain(",Y,N^FD5901234567893^FS");
        // One ^FD for the barcode payload only - HRI comes from the Y flag, not a second text field.
        System.Text.RegularExpressions.Regex.Matches(zpl, @"\^FD5901234567893\^FS").Count.Should().Be(1);
        zpl.Should().NotContain("^FB");
    }

    [Fact]
    public void Render_uses_field_block_alignment()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 50,
            Elements =
            [
                new LayoutElement
                {
                    Kind = LayoutElementKind.Text,
                    FieldKey = "name",
                    XMm = 5,
                    YMm = 5,
                    WidthMm = 90,
                    HeightMm = 10,
                    FontSizePt = 18,
                    Alignment = LabelTextAlignment.Center
                }
            ]
        };

        var zpl = _sut.Render(layout, new Dictionary<string, string> { ["name"] = "Earl Grey" },
            new LabelSize { WidthMm = 100, HeightMm = 50, Dpi = 203 });

        zpl.Should().Contain("^FB");
        zpl.Should().Contain(",C,");
    }

    [Fact]
    public void Render_scales_when_print_size_differs()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            Elements =
            [
                new LayoutElement
                {
                    Kind = LayoutElementKind.Text,
                    FieldKey = "name",
                    XMm = 10,
                    YMm = 10,
                    WidthMm = 40,
                    HeightMm = 8,
                    FontSizePt = 14
                }
            ]
        };

        var small = _sut.Render(layout, new Dictionary<string, string> { ["name"] = "Tea" },
            new LabelSize { WidthMm = 50, HeightMm = 50, Dpi = 203 });
        var large = _sut.Render(layout, new Dictionary<string, string> { ["name"] = "Tea" },
            new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 });

        small.Should().Contain("^PW");
        large.Should().Contain("^PW");
        small.Should().NotBe(large);
    }

    [Fact]
    public void Render_center_barcode_differs_from_left_alignment()
    {
        var centered = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            Elements =
            [
                new LayoutElement
                {
                    Kind = LayoutElementKind.Barcode,
                    FieldKey = "barcode",
                    XMm = 15,
                    YMm = 65,
                    WidthMm = 40,
                    HeightMm = 20,
                    Alignment = LabelTextAlignment.Center
                }
            ]
        };
        var left = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            Elements =
            [
                new LayoutElement
                {
                    Kind = LayoutElementKind.Barcode,
                    FieldKey = "barcode",
                    XMm = 15,
                    YMm = 65,
                    WidthMm = 40,
                    HeightMm = 20,
                    Alignment = LabelTextAlignment.Left
                }
            ]
        };

        var values = new Dictionary<string, string> { ["barcode"] = "5901234567893" };
        var size = new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 };
        var centeredZpl = _sut.Render(centered, values, size);
        var leftZpl = _sut.Render(left, values, size);

        centeredZpl.Should().NotBe(leftZpl);
        centeredZpl.Should().Contain("^BE");
    }

    [Fact]
    public void Render_rows_side_by_side_columns_without_overlap_origin()
    {
        var layout = DataBootstrapper.CreateTeaLayout();
        var values = DataBootstrapper.CreateSampleValues();
        var zpl = _sut.Render(layout, values, new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 });

        zpl.Should().Contain("100 g");
        zpl.Should().Contain("2026-12-31");
        zpl.Should().Contain("Earl Grey");
        zpl.Should().Contain("^BE");
        // Two text fields on the weight/expiry row should both render
        System.Text.RegularExpressions.Regex.Matches(zpl, @"\^FD").Count.Should().BeGreaterThan(4);
    }

    [Fact]
    public void BarcodeGeometry_AlignedOriginY_supports_top_center_bottom()
    {
        BarcodeGeometry.AlignedOriginY(LabelVerticalAlignment.Top, 10, 100, 40).Should().Be(10);
        BarcodeGeometry.AlignedOriginY(LabelVerticalAlignment.Center, 10, 100, 40).Should().Be(40);
        BarcodeGeometry.AlignedOriginY(LabelVerticalAlignment.Bottom, 10, 100, 40).Should().Be(70);
    }

    [Fact]
    public void Render_vertical_center_shifts_text_origin_y()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            MarginTopPercent = 0,
            MarginBottomPercent = 0,
            MarginLeftPercent = 0,
            MarginRightPercent = 0,
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 100,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 14,
                            Alignment = LabelTextAlignment.Left,
                            VerticalAlignment = LabelVerticalAlignment.Center
                        }
                    ]
                }
            ]
        };

        var printSize = new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 };
        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["name"] = "Tea" },
            printSize);

        // Slot is full label height; one-line cell centered must not start at y=0.
        var m = System.Text.RegularExpressions.Regex.Match(zpl, @"\^FO0,(\d+)\^");
        m.Success.Should().BeTrue();
        int.Parse(m.Groups[1].Value).Should().BeGreaterThan(100);
    }

    [Fact]
    public void Normalize_migrates_flat_elements_into_rows()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            MarginPercent = 4,
            Elements =
            [
                new LayoutElement { FieldKey = "weight", YMm = 32, HeightMm = 8, XPercent = 0, WidthPercent = 48 },
                new LayoutElement { FieldKey = "expiryDate", YMm = 32, HeightMm = 8, XPercent = 52, WidthPercent = 48 }
            ]
        };

        layout.Normalize();
        layout.Rows.Should().HaveCount(1);
        layout.Rows[0].Columns.Should().HaveCount(2);
        layout.Elements.Should().BeEmpty();
    }

    [Fact]
    public void PackRows_applies_row_gap_between_rows()
    {
        var layout = new LabelLayout
        {
            RowGapPercent = 5,
            VerticalAlignment = LabelVerticalAlignment.Top,
            Rows =
            [
                new LayoutRow { HeightPercent = 20, Columns = [new LayoutElement { FieldKey = "name" }] },
                new LayoutRow { HeightPercent = 20, Columns = [new LayoutElement { FieldKey = "weight" }] }
            ]
        };

        layout.PackRows();
        layout.Rows[0].YPercent.Should().Be(0);
        layout.Rows[1].YPercent.Should().Be(25);
    }

    [Fact]
    public void PackRows_centers_stack_when_content_vertical_is_center()
    {
        var layout = new LabelLayout
        {
            RowGapPercent = 0,
            VerticalAlignment = LabelVerticalAlignment.Center,
            Rows =
            [
                new LayoutRow { HeightPercent = 20, Columns = [new LayoutElement { FieldKey = "name" }] }
            ]
        };

        layout.PackRows();
        layout.Rows[0].YPercent.Should().Be(40);
    }

    [Fact]
    public void PackRows_pins_stack_to_bottom()
    {
        var layout = new LabelLayout
        {
            RowGapPercent = 0,
            VerticalAlignment = LabelVerticalAlignment.Bottom,
            Rows =
            [
                new LayoutRow { HeightPercent = 30, Columns = [new LayoutElement { FieldKey = "name" }] }
            ]
        };

        layout.PackRows();
        layout.Rows[0].YPercent.Should().Be(70);
    }

    [Fact]
    public void Render_layout_bottom_alignment_shifts_row_origin()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            MarginTopPercent = 0,
            MarginBottomPercent = 0,
            MarginLeftPercent = 0,
            MarginRightPercent = 0,
            RowGapPercent = 0,
            VerticalAlignment = LabelVerticalAlignment.Bottom,
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 20,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 14,
                            Alignment = LabelTextAlignment.Left,
                            VerticalAlignment = LabelVerticalAlignment.Top
                        }
                    ]
                }
            ]
        };

        var printSize = new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 };
        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["name"] = "Tea" },
            printSize);

        // 20% of 799 ≈ 160; bottom => y ≈ 639
        var m = System.Text.RegularExpressions.Regex.Match(zpl, @"\^FO0,(\d+)\^");
        m.Success.Should().BeTrue();
        int.Parse(m.Groups[1].Value).Should().BeGreaterThan(500);
    }

    [Fact]
    public void Render_left_alignment_respects_layout_margin()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            MarginPercent = 10,
            Elements =
            [
                new LayoutElement
                {
                    Kind = LayoutElementKind.Text,
                    FieldKey = "name",
                    XPercent = 0,
                    WidthPercent = 100,
                    YMm = 0,
                    HeightMm = 10,
                    FontSizePt = 14,
                    Alignment = LabelTextAlignment.Left
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["name"] = "Tea" },
            new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 });

        // Flat element migrates to a row; left edge includes layout margin (~10% of 799 ≈ 80)
        zpl.Should().Contain("^FO80,");
    }

    [Fact]
    public void Render_row_width_percent_and_alignment_shift_band()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            MarginTopPercent = 0,
            MarginBottomPercent = 0,
            MarginLeftPercent = 0,
            MarginRightPercent = 0,
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 100,
                    WidthPercent = 50,
                    Alignment = LabelTextAlignment.Center,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 14,
                            Alignment = LabelTextAlignment.Left
                        }
                    ]
                }
            ]
        };

        var printSize = new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 };
        var contentW = printSize.WidthDots;
        var (_, bandW) = layout.Rows[0].ResolveBand(0, contentW);
        var expectedX = (int)Math.Round((contentW - bandW) / 2.0);

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["name"] = "Tea" },
            printSize);

        zpl.Should().Contain($"^FO{expectedX},");
    }

    [Fact]
    public void LayoutRow_ResolveBand_supports_left_center_right()
    {
        var row = new LayoutRow { WidthPercent = 40, Alignment = LabelTextAlignment.Left };
        row.ResolveBand(10, 100).Should().Be((10, 40));

        row.Alignment = LabelTextAlignment.Center;
        row.ResolveBand(10, 100).Should().Be((40, 40));

        row.Alignment = LabelTextAlignment.Right;
        row.ResolveBand(10, 100).Should().Be((70, 40));
    }

    [Fact]
    public void LayoutRow_ResolveSlots_space_between_puts_first_and_last_on_edges()
    {
        var row = new LayoutRow
        {
            Justify = RowJustify.SpaceBetween,
            Columns =
            [
                new LayoutElement { FieldKey = "a", WidthPercent = 0 },
                new LayoutElement { FieldKey = "b", WidthPercent = 0 }
            ]
        };

        var slots = row.ResolveSlots(0, 100, fallbackGapPercent: 2);
        slots.Should().HaveCount(2);
        slots[0].X.Should().Be(0);
        (slots[1].X + slots[1].Width).Should().BeApproximately(100, 0.01);
        slots[0].Width.Should().BeApproximately(slots[1].Width, 0.01);
        slots[0].Width.Should().BeLessThan(50);
    }

    [Fact]
    public void LayoutRow_ResolveSlots_fill_stretches_equal_columns()
    {
        var row = new LayoutRow
        {
            Justify = RowJustify.Fill,
            GapPercent = 0,
            Columns =
            [
                new LayoutElement { FieldKey = "a", WidthPercent = 0 },
                new LayoutElement { FieldKey = "b", WidthPercent = 0 }
            ]
        };

        var slots = row.ResolveSlots(10, 100, fallbackGapPercent: 0);
        slots[0].Should().Be((10, 50));
        slots[1].Should().Be((60, 50));
    }

    [Fact]
    public void LayoutRow_ResolveSlots_respects_element_width_percent_and_prevents_overlap()
    {
        var row = new LayoutRow
        {
            Justify = RowJustify.Start,
            GapPercent = 0,
            Columns =
            [
                new LayoutElement { FieldKey = "a", WidthPercent = 40 },
                new LayoutElement { FieldKey = "b", WidthPercent = 40 }
            ]
        };

        var slots = row.ResolveSlots(0, 100, 0);
        slots[0].Width.Should().BeApproximately(40, 0.01);
        slots[1].Width.Should().BeApproximately(40, 0.01);
        slots[1].X.Should().BeApproximately(40, 0.01);

        row.Columns[1].WidthPercent = 0;
        row.MaxWidthPercentFor(0, 0).Should().Be(99);
        row.ClampWidthPercent(0, 90, 0).Should().Be(90);
        row.Columns[1].WidthPercent = 40;
        row.ClampWidthPercent(0, 90, 0).Should().Be(60);
    }

    [Fact]
    public void Render_asymmetric_margins_use_left_and_top()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            MarginLeftPercent = 20,
            MarginRightPercent = 5,
            MarginTopPercent = 15,
            MarginBottomPercent = 5,
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 100,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 14,
                            Alignment = LabelTextAlignment.Left,
                            VerticalAlignment = LabelVerticalAlignment.Top
                        }
                    ]
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["name"] = "Tea" },
            new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 });

        // 20% of 799 ≈ 160 left; 15% of 799 ≈ 120 top
        zpl.Should().Contain("^FO160,120");
    }

    [Fact]
    public void Normalize_allows_four_columns()
    {
        var layout = new LabelLayout
        {
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 100,
                    Columns =
                    [
                        new LayoutElement { FieldKey = "a", Kind = LayoutElementKind.Text },
                        new LayoutElement { FieldKey = "b", Kind = LayoutElementKind.Text },
                        new LayoutElement { FieldKey = "c", Kind = LayoutElementKind.Text },
                        new LayoutElement { FieldKey = "d", Kind = LayoutElementKind.Text }
                    ]
                }
            ]
        };

        layout.Normalize();
        layout.Rows[0].Columns.Should().HaveCount(4);
    }

    [Fact]
    public void FontMetrics_preview_matches_print_scale_ratio()
    {
        var layout = new LabelLayout { DesignWidthMm = 100, DesignHeightMm = 100 };
        var print = new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 };
        var dots = LabelFontMetrics.FontHeightDots(36, layout, print);
        var dip = LabelFontMetrics.PreviewFontDip(36, layout, print, canvasHeight: 400);
        dip.Should().BeApproximately(dots * (400.0 / print.HeightDots), 0.6);
    }

    [Fact]
    public void FontMetrics_max_pt_with_fit_factor_is_stricter()
    {
        var layout = new LabelLayout { DesignWidthMm = 100, DesignHeightMm = 100 };
        var print = new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 };
        var loose = LabelFontMetrics.MaxFontSizePtForHeight(80, layout, print, fitFactor: 1.0);
        var tight = LabelFontMetrics.MaxFontSizePtForHeight(80, layout, print, fitFactor: 0.82);
        tight.Should().BeLessThanOrEqualTo(loose);
        var dots = LabelFontMetrics.FontHeightDots(tight, layout, print);
        dots.Should().BeLessThanOrEqualTo((int)Math.Ceiling(80 * 0.82) + 1);
    }

    [Fact]
    public void FontMetrics_max_pt_fits_content_height()
    {
        var layout = new LabelLayout { DesignWidthMm = 100, DesignHeightMm = 100 };
        var print = new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 };
        var maxPt = LabelFontMetrics.MaxFontSizePtForHeight(80, layout, print);
        var dots = LabelFontMetrics.FontHeightDots(maxPt, layout, print);
        dots.Should().BeLessThanOrEqualTo(80);
    }

    [Fact]
    public void Render_bold_text_writes_double_strike_and_underline()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            MarginPercent = 0,
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 100,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 20,
                            FontBold = true,
                            FontUnderline = true,
                            FontFamily = "Arial"
                        }
                    ]
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["name"] = "Tea" },
            new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 });

        System.Text.RegularExpressions.Regex.Matches(zpl, @"\^FDTea\^FS").Count.Should().Be(2);
        zpl.Should().Contain("^GB");
    }

    [Fact]
    public void Render_prefixes_text_with_display_name_when_enabled()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 50,
            MarginPercent = 0,
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 100,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "composition",
                            FontSizePt = 12,
                            ShowPrefix = true
                        }
                    ]
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["composition"] = "Black tea" },
            new LabelSize { WidthMm = 100, HeightMm = 50, Dpi = 203 },
            fieldLabels: new Dictionary<string, string> { ["composition"] = "Composition" });

        zpl.Should().Contain("^FDComposition: Black tea^FS");
    }

    [Fact]
    public void Render_skips_prefix_when_disabled()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 50,
            MarginPercent = 0,
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 100,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "composition",
                            FontSizePt = 12,
                            ShowPrefix = false
                        }
                    ]
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["composition"] = "Black tea" },
            new LabelSize { WidthMm = 100, HeightMm = 50, Dpi = 203 },
            fieldLabels: new Dictionary<string, string> { ["composition"] = "Composition" });

        zpl.Should().Contain("^FDBlack tea^FS");
        zpl.Should().NotContain("Composition:");
    }

    [Fact]
    public void Render_uses_per_side_element_margins()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            MarginPercent = 0,
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 100,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 14,
                            VerticalAlignment = LabelVerticalAlignment.Top,
                            ShowPrefix = false,
                            MarginLeftPercent = 10,
                            MarginTopPercent = 20,
                            MarginRightPercent = 0,
                            MarginBottomPercent = 0
                        }
                    ]
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["name"] = "Tea" },
            new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 });

        // 100mm @ 203dpi ≈ 799 dots; left 10% ≈ 80, top 20% ≈ 160
        zpl.Should().Contain("^FO80,160");
    }

    [Fact]
    public void Render_formats_newlines_as_zpl_soft_breaks_and_cleans_markdown()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            Rows =
            [
                new LayoutRow
                {
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "desc",
                            FontSizePt = 10,
                            ShowPrefix = false
                        }
                    ]
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["desc"] = "Line1\r\n**BoldText**\nLine3" },
            new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 });

        zpl.Should().Contain("^FDLine1\\&BoldText\\&Line3^FS");
    }

    [Fact]
    public void Render_uses_row_margins_to_inset_slot()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            MarginPercent = 0,
            Rows =
            [
                new LayoutRow
                {
                    HeightPercent = 50,
                    MarginLeftPercent = 10,
                    MarginTopPercent = 10,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 14,
                            ShowPrefix = false
                        }
                    ]
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["name"] = "Tea" },
            new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 });

        // 100mm @ 203dpi = 799 dots. Left 10% = 80, Top 10% of contentHeight (80 dots)
        zpl.Should().Contain("^FO80,");
    }

    [Fact]
    public void Render_uses_utf8_character_set_ci28()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 50,
            Rows =
            [
                new LayoutRow
                {
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 12,
                            ShowPrefix = false
                        }
                    ]
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["name"] = "Zażółć" },
            new LabelSize { WidthMm = 100, HeightMm = 50, Dpi = 203 });

        zpl.Should().Contain("^CI28");
        zpl.Should().NotContain("^CI19");
        zpl.Should().Contain("Zażółć");
    }

    [Fact]
    public void Render_single_line_text_does_not_request_extra_fb_lines()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            MarginPercent = 0,
            Rows =
            [
                new LayoutRow
                {
                    // Tall slot that previously inflated ^FB max lines and left a blank band.
                    HeightPercent = 40,
                    AutoHeight = false,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 14,
                            ShowPrefix = false,
                            VerticalAlignment = LabelVerticalAlignment.Top
                        }
                    ]
                }
            ]
        };

        var zpl = _sut.Render(
            layout,
            new Dictionary<string, string> { ["name"] = "Herbata" },
            new LabelSize { WidthMm = 100, HeightMm = 100, Dpi = 203 });

        var m = System.Text.RegularExpressions.Regex.Match(zpl, @"\^FB\d+,(\d+),");
        m.Success.Should().BeTrue();
        int.Parse(m.Groups[1].Value).Should().Be(1);
    }

    [Fact]
    public void LayoutRow_AutoHeight_single_line_stays_near_font_mm()
    {
        var row = new LayoutRow
        {
            AutoHeight = true,
            Columns =
            [
                new LayoutElement
                {
                    Kind = LayoutElementKind.Text,
                    FieldKey = "name",
                    FontSizePt = 10,
                    ShowPrefix = false
                }
            ]
        };

        var hPct = row.CalculateAutoHeightPercent(
            50.0,
            new Dictionary<string, string> { ["name"] = "Herbata" },
            100.0);

        // 10pt ≈ 3.53 mm → ~7% of 50 mm content; old 1.38× + 2 mm pad pushed this much higher.
        hPct.Should().BeLessThan(12.0);
        hPct.Should().BeGreaterThan(4.0);
    }

    [Fact]
    public void PackRows_dynamically_adjusts_row_height_when_element_font_size_changes()
    {
        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            Rows =
            [
                new LayoutRow
                {
                    AutoHeight = true,
                    Columns =
                    [
                        new LayoutElement
                        {
                            Kind = LayoutElementKind.Text,
                            FieldKey = "name",
                            FontSizePt = 10
                        }
                    ]
                }
            ]
        };

        layout.PackRows();
        var initialHeight = layout.Rows[0].HeightPercent;

        layout.Rows[0].Columns[0].FontSizePt = 36;
        layout.PackRows();
        var largerHeight = layout.Rows[0].HeightPercent;

        largerHeight.Should().BeGreaterThan(initialHeight);
    }

    [Fact]
    public void PackRows_stacks_multiple_rows_sequentially_without_overlapping()
    {
        var row1 = new LayoutRow
        {
            HeightPercent = 20,
            AutoHeight = false,
            Columns = [new LayoutElement { FieldKey = "name", FontSizePt = 14 }]
        };
        var row2 = new LayoutRow
        {
            HeightPercent = 30,
            AutoHeight = false,
            Columns = [new LayoutElement { FieldKey = "weight", FontSizePt = 14 }]
        };

        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 100,
            RowGapPercent = 5,
            VerticalAlignment = LabelVerticalAlignment.Top,
            Rows = [row1, row2]
        };

        layout.PackRows();

        row1.YPercent.Should().Be(0);
        row2.YPercent.Should().Be(25); // 20 + 5
    }

    [Fact]
    public void LayoutElement_default_alignment_is_center()
    {
        var el = new LayoutElement();
        el.Alignment.Should().Be(LabelTextAlignment.Center);
        el.VerticalAlignment.Should().Be(LabelVerticalAlignment.Center);
        el.ShowPrefix.Should().Be(false);
        el.EffectiveShowPrefix.Should().BeFalse();
    }

    [Fact]
    public void LayoutRow_and_LabelLayout_default_alignments_are_center()
    {
        var row = new LayoutRow();
        row.Alignment.Should().Be(LabelTextAlignment.Center);

        var layout = new LabelLayout();
        layout.VerticalAlignment.Should().Be(LabelVerticalAlignment.Center);
    }

    [Fact]
    public void Render_emits_divider_lines_when_DividerTop_and_DividerBottom_enabled()
    {
        var row = new LayoutRow
        {
            DividerTop = true,
            DividerBottom = true,
            DividerThicknessPt = 0.5,
            DividerWidthPercent = 80.0,
            HeightPercent = 30,
            Columns = [new LayoutElement { FieldKey = "title", FontSizePt = 14 }]
        };

        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 50,
            Rows = [row]
        };

        var zpl = _sut.Render(layout, new Dictionary<string, string> { ["title"] = "Test" }, new LabelSize { WidthMm = 100, HeightMm = 50, Dpi = 203 });

        // Should contain ^GB commands for both top and bottom dividers
        zpl.Should().Contain("^GB");
        var gbMatches = System.Text.RegularExpressions.Regex.Matches(zpl, @"\^GB\d+,\d+,\d+\^FS");
        gbMatches.Count.Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public void Render_positions_divider_lines_with_symmetric_row_margin()
    {
        var row = new LayoutRow
        {
            DividerBottom = true,
            DividerThicknessPt = 0.5,
            DividerWidthPercent = 80.0,
            MarginBottomPercent = 15.0,
            HeightPercent = 50,
            Columns = [new LayoutElement { FieldKey = "title", FontSizePt = 14 }]
        };

        var layout = new LabelLayout
        {
            DesignWidthMm = 100,
            DesignHeightMm = 50,
            Rows = [row]
        };

        // 50mm height @ 203 DPI = 400 dots total height
        // rowHeight = 50% of 400 = 200 dots
        // MarginBottomPercent = 15% of 200 dots = 30 dots
        // bottomDividerY = 200 - 30 - (1/2) = 169 or 170 dots
        var zpl = _sut.Render(layout, new Dictionary<string, string> { ["title"] = "Test" }, new LabelSize { WidthMm = 100, HeightMm = 50, Dpi = 203 });

        zpl.Should().Contain("^GB");
        // Ensure the FO position for the divider sits in the middle of the bottom margin (centered stack: rowTop=108, rowHeight=184, bottomMargin=55 -> Y=264)
        zpl.Should().Contain("^FO106,264^GB588,1,1^FS");
    }

    [Fact]
    public void PackRows_SpaceBetween_distributes_rows_evenly_from_top_to_bottom()
    {
        var layout = new LabelLayout
        {
            VerticalAlignment = LabelVerticalAlignment.SpaceBetween,
            Rows =
            [
                new LayoutRow { HeightPercent = 20, AutoHeight = false },
                new LayoutRow { HeightPercent = 20, AutoHeight = false },
                new LayoutRow { HeightPercent = 20, AutoHeight = false }
            ]
        };

        layout.PackRows();

        layout.Rows[0].YPercent.Should().Be(0);
        layout.Rows[1].YPercent.Should().Be(40);
        layout.Rows[2].YPercent.Should().Be(80);
    }

    [Fact]
    public void PackRows_SpaceEvenly_distributes_rows_with_equal_outer_and_inner_gaps()
    {
        var layout = new LabelLayout
        {
            VerticalAlignment = LabelVerticalAlignment.SpaceEvenly,
            Rows =
            [
                new LayoutRow { HeightPercent = 20, AutoHeight = false },
                new LayoutRow { HeightPercent = 20, AutoHeight = false },
                new LayoutRow { HeightPercent = 20, AutoHeight = false }
            ]
        };

        layout.PackRows();

        layout.Rows[0].YPercent.Should().Be(10);
        layout.Rows[1].YPercent.Should().Be(40);
        layout.Rows[2].YPercent.Should().Be(70);
    }
}
