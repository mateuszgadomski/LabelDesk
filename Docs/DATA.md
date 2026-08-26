# Data

Root: `%LocalAppData%\LabelDesk\Data`

- `settings.json` - includes `labelSize`, `customLabelSizes` (user presets), printer, theme, language, `barcodeInputMode` (`Scanner` | `Keyboard`)
- `Products/{barcode}.json`
- `ProductTypes/{typeId}/type.json` - `typeId` is `Tea` (seed) or numeric (`1`, `2`, …); fields include `sortOrder`; roles Product / PrintVariable / TypeConstant / Dynamic
- `ProductTypes/{typeId}/layout.json` - `marginTopPercent` / `marginBottomPercent` / `marginLeftPercent` / `marginRightPercent` (legacy `marginPercent` fills unset sides); `rowGapPercent`, `columnGapPercent`; `verticalAlignment` (Top|Center|Bottom|SpaceBetween|SpaceAround|SpaceEvenly for the packed row stack); `rows` with optional `name`, `yPercent` / `heightPercent` / `widthPercent` (default 100) / `alignment` (Left|Center|Right for the row band) / `justify` (Fill|Start|Center|End|SpaceBetween|SpaceAround|SpaceEvenly) / `gapPercent` and 1-4 `columns` (each may set `widthPercent` as % of the row band; `0` = auto; resolve scales down to avoid overlap; `alignment` horizontal; `verticalAlignment` Top|Center|Bottom). Text columns may set `fontFamily` (Windows family name, e.g. `Arial`; legacy Zebra `0`/`A`/`B`… still load), `fontSizePt`, `fontBold`, `fontItalic`, `fontUnderline`, `showPrefix` (default true), `prefixUseColon` (adds `:` after generated prefix), `prefixOnNewLine` (render prefix and value in separate lines), `prefixBold` / `prefixItalic` / `prefixUnderline` (optional style overrides for prefix), `prefixFontSizePt` / `prefixFontFamily` (optional prefix font overrides), and per-side element insets `marginTop/Bottom/Left/RightPercent` (legacy uniform `marginPercent`). Legacy flat `elements` migrate via `Normalize()`

- `History/yyyy-MM-dd.json`
- `Logs/yyyy-MM-dd.log`
