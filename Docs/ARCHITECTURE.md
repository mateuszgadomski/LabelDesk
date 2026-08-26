# Architecture

## Layers

- **Models** - products, types, layouts, settings, dynamic rules, Result
- **Services** - JSON repositories, barcode, theme, localization, dynamic fields, print pipeline, `UiStatus`, `ErrorKeys`
- **Printing** - `WindowsRawPrinterService` sends RAW bytes via winspool
- **ViewModels / Views** - Manage, Print, History, Types (overview preview + Fields/Layout editors), Help (Guide / Changelog / Security), Settings
- **Page chrome** - `IPageChrome` drives MainShell header (title + description) and fixed bottom bar (Back | status | secondary/primary actions). Pages do not duplicate that chrome.
- **Localization** - `Localization/{en|pl}/*.json` one file per UI area (Print, Manage, Help, Error, Field, ...); `LocalizationService` merges them at startup
- **Help content** - `HelpContent/{en|pl}/guide-topics.json` and `whats-new.json` copied to output; `HelpContentService` loads and caches them (EN fallback if a language file is missing)
- **Docs in app** - `Docs/*.md` copied to output; Help resolves `USER_GUIDE`, `CHANGELOG`, `SECURITY`, and `LICENSE` by UI language
- **Help markdown render** - `HelpMarkdownRenderer` maps headings/lists/code blocks plus inline `**bold**` and `` `code` `` to themed `FlowDocument` blocks; Changelog uses a timeline-styled renderer with release-date markers
- Layout editing is hosted inside Types (no separate Layout nav); `LayoutEditorViewModel` is shared and split into concern partials (Localization, Selection, Inspector, Persistence, Structure, Preview) with `LayoutPercentParsing` for gap/percent text
- `TypesViewModel` concern partials: Localization, Navigation, Fields, Persistence, SampleProduct; companion types `FieldEditItem`, `RoleOption`, `TypesViewMode`
- `HelpViewModel` concern partials: Localization, Navigation, Markdown; `HelpSection` enum; markdown/`FlowDocument` rendering in `HelpMarkdownRenderer`
- Label layout models: `LabelLayout.cs`, `LayoutRow.cs`, `LayoutElement.cs` (same namespace)
- Bootstrap seeds Tea once; duplicate field keys in type.json are deduped on read/repair
- Label layout uses `Rows` (`YPercent` / `HeightPercent` / `WidthPercent` default 100 / row `Alignment` L|C|R / `Justify` Fill|Start|Center|End|SpaceBetween|SpaceAround|SpaceEvenly, 1-4 `Columns` with per-column `widthPercent` 0=auto or % of row band, `GapPercent`) inside per-side margins; layout `verticalAlignment` (Top|Center|Bottom|SpaceBetween|SpaceAround|SpaceEvenly) offsets / distributes the packed row stack in the content band; per-element per-side `marginTop/Bottom/Left/RightPercent` (legacy uniform `marginPercent`); legacy flat `Elements` migrate via `Normalize()`
- Layout editor keeps a deep-cloned draft; only **Save layout** writes disk; Back (shell footer) discards dirty
- Layout selection scopes: Layout / Row / Element; `rowGapPercent` + `columnGapPercent` pack rows and columns
- Label render: `PackRows()` (content vertical) → row band → column slots → text/barcode with horizontal `Alignment` + vertical `VerticalAlignment` inside the slot; preview, PDF, and thermal print share one WPF raster (`LabelPdfExportService`); thermal jobs encode that bitmap as ZPL `^GFA` (`ZplGraphicEncoder`) for 1:1 glyphs/spacing; text ZPL (`LabelRenderer`, `^CI28` UTF-8) remains for tests/diagnostics; Auto height uses `LabelTextMeasure` (FormattedText) instead of padded heuristics; shared `BarcodeGeometry` and `LabelFontMetrics` for module, HRI digit size, and pt scale; Windows `fontFamily`; bold/italic/underline applied via `FormattedText.SetFontWeight` / `SetFontStyle` (not baked into `Typeface`, so faces without a true Bold still embolden); optional text `ShowPrefix` uses field display name and supports advanced prefix options: optional `:` separator, `prefixOnNewLine`, and independent prefix style overrides (`prefixBold`, `prefixItalic`, `prefixUnderline`, `prefixFontSizePt`, `prefixFontFamily`)
- Preview canvas aspect follows Settings `LabelSize`; under preview current size (mm + DPI) and a Settings link opens Printer & label; preview data source can be switched between `DataBootstrapper.CreateSampleValues` and a real product selected from the current type (same source used by PDF export)
- UI tokens in `Themes/Light.xaml` + `Dark.xaml`; styles in `Shared.xaml` (Primary/Secondary/Ghost/Danger/Nav/Tab/PageFooter). Layout rhythm: `PagePadding`, `PageHeaderGap`, `PageFooterGap` / `PageFooterPadding`, `ColumnGap`, `InlineActionGap`, `CardInnerPadding`. Light theme uses a brighter Accent for better balance with dark body text; selected nav/tabs/lists use Accent + OnAccent
- Tips / About rails use shared `TipsCardStyle`; reusable step/callout guidance uses shared `TipCalloutStyle`
- Settings is two columns: tabs (Printer & label / Appearance / Input / Data) on the left; About (version, author, contact, GitHub, changelog, license) on the right
- New type Ids are numeric strings (`1`, `2`, …); seed Tea keeps Id `Tea`
- New template flow starts in Fields (definitions first), then continues to Layout via explicit CTA

## Operator status and errors

- Services return `Result` with `ErrorKeys.*` (stable keys), not localized prose
- UI calls `ILocalizationService.LocalizeMessage` / `UiStatus` so EN/PL stay consistent
- `LocalizeMessage` resolution order: current language -> EN fallback -> legacy English prose map -> `Error.Generic`
- Forgotten or unknown error keys never show the raw key to the operator; they show the generic PL/EN message
- `StatusTextStyle` turns red when `IsStatusError` or `Status.IsError` is true

## Print pipeline

Barcode scan -> product lookup -> product type + layout -> WPF label raster (same as PDF) -> thermal: ZPL `^GFA` RAW / office: XPS document -> history entry

## Import pipeline

External file (.csv, .xlsx, .xlsm, .xls) -> `IFileTableReader` -> column & row extraction -> `ITextExtractionEngine` (rules: full value, after text, between markers, prefix strip, word count, regex, fallback) -> live preview validation -> `IProductImportService` -> barcode normalization & duplicate policy -> `IProductRepository` batch write -> operation summary & logs

## Extensibility

- New product types: add type definition + layout
- New storage: implement repository interfaces
- New printers: implement `IPrinterService`
- New file parsers / extractors: extend `IFileTableReader` and `ITextExtractionEngine`
- New UI strings: add keys to the matching `Localization/en/*.json` and `Localization/pl/*.json` files
