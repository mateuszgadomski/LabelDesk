# Testing

## Unit tests

```bash
dotnet test
```

Covered: barcode validation, ZPL render/scale, graphic ZPL (`^GFA`) encoding, auto-height text measure, layout gap decimal parsing (`LayoutPercentParsing`), CSV import encoding detection (UTF-8 / UTF-16 BOM / Windows-1250 fallback), layout content vertical alignment JSON round-trip (incl. SpaceEvenly), product repository CRUD, Result, history cleanup, HelpContent JSON load (guide topics / What's New for EN and PL).

## Manual

- HID scanner into Print box (Enter terminator)
- Focus quantity, then HID scan (Scanner mode): quantity stays, barcode fills, Enter prints
- Focus quantity, press **E**: edit mode toggles
- Keyboard mode in Settings: type barcode, Enter or **Print** submits; quantity focus is not stolen
- Shared page chrome: top title/description; bottom Back/status/actions
- Label templates: overview preview; single overview entry to Edit; contextual Edit field action in Label editor mode after selecting a field; left action group is vertical/full-width with no clipped labels; field icons on select; Clone/Delete icons; numeric id; tips right rail
- Layout **Structure**: Layout/Row/Field use distinct theme colors; titles centered; tip directly above preview canvas; under preview current size (mm + DPI) and “change label size in Settings” link opens Printer & label; dashed margin outside fields (clearance from glyphs); empty layout shows primary **Add row** under Structure; no field combo on row; Tea seed named rows; no duplicate rows when switching types
- Layout preview source: when picker is open, outer **Choose from list** button is hidden; close action available inside picker panel
- Layout save: **Save layout** dimmed until dirty; unsaved tip beside Save on footer (not above preview)
- Layout barcode: preview shows real EAN-13/Code128 bars; width/height follow print module math (`BarcodeGeometry`) and row height; HRI toggle reflected on preview with larger readable digits matching PDF/print
- Layout **Download PDF**: footer secondary on Edit layout; PDF page = Settings label mm; raster = printer DPI; sample values; opens after save
- Layout text **Show prefix** (default on): preview and ZPL use `{Display name}: {value}`; toggle in field Edit panel
- Layout prefix UX: **Show prefix** is below base text settings; advanced prefix options are grouped in a separate framed block
- Layout element margins: per-side top/bottom/left/right in Edit; legacy uniform `marginPercent` still loads
- Layout row: **Width (%)** less than 100 plus **Row alignment** (Left/Center/Right) place a narrower band; columns pack inside that band
- Layout row: **Column layout** Fill vs Start/Center/End/Space between|around|evenly; Gap (%) hidden for Space\* modes; preview matches print slots
- Layout field: **Width (% of row)** (0 = auto); editor clamps so multi-field slots cannot overlap; resolve also scales if needed
- Layout field: **Horizontal** Left/Center/Right and **Vertical** Top/Middle/Bottom match preview, ZPL, and PDF
- Layout **Content vertical** Top/Middle/Bottom: packed row stack offset; PDF/ZPL use the same Y% as preview

- Layout per-side margins (top/bottom/left/right, default 4%): shaded on preview; up to 4 columns (tiles left-aligned); Settings label size drives canvas aspect
- Scrollbars: thin modern track with visible gutter in light and dark
- Shared page chrome: top title/description; bottom Back/status/actions with shared `PageFooterGap`
- Settings / Types side rails and shell padding use shared layout spacing tokens
- Settings tabs: Printer & label / Appearance / Input / Data; About card on the right (license + security links); open Printer & label from layout size link
- Help tabs: Guide / What's new / Security / License
- Nav/tab selected state uses Accent
- Physical Zebra RAW output (graphic `^GFA` matches preview/PDF for Polish text and spacing)
- Theme Auto around configured light hours
- Language switch EN/PL
