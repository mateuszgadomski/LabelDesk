# LabelDesk

[Polski](README.pl.md)

Windows desktop app for designing product label templates and printing them (ZPL thermal printers and Windows-driver office printers).

Define a template once (fields + layout). Day-to-day work is scan barcode → print. Data stays on the PC as JSON under `%LocalAppData%\LabelDesk\Data` - no cloud, no telemetry. A database storage provider is planned behind the same repository interfaces.

| | |
|-|-|
| **Author** | Mateusz Gadomski |
| **GitHub** | [github.com/mateuszgadomski](https://github.com/mateuszgadomski) |
| **Contact** | mateusz.gadomski.dev@gmail.com |
| **License** | [MIT](LICENSE) - private and commercial use; keep the copyright notice when you redistribute |
| **Stack** | C# / .NET 10 / WPF / MVVM + DI / xUnit |

---

## Download

Packaged Windows x64 build: [Releases](https://github.com/mateuszgadomski/LabelDesk/releases).

Unpack the folder and run `LabelDesk.exe` (keep the whole folder together). Building from source is below.

---

## Features

Sidebar: **Printing** (Print, History) · **Manage** (Templates, Labels) · **App** (Settings, Import, Help). UI: English / Polish. Shared chrome: title at the top, status + actions on the bottom bar.

Screenshots (**1600 × 900**) sit under each section below.

Operator walkthrough with the same scope: [USER_GUIDE.en.md](Docs/USER_GUIDE.en.md) · [PL](Docs/USER_GUIDE.pl.md).

### Print

Main station for scanning and printing.

- Barcode field: scan (HID) or type; placeholder stays visible until text is entered; accent border on focus
- Mode badge from Settings: **Mode: Scanner** or **Mode: Keyboard**
- **Enter** or **Print label** sends the job
- Copies: `-` / `+`, typed quantity, presets **1 / 5 / 10 / 25 / 50**, **Save as default**; after a successful print quantity resets to 1
- Active printer line, **Test print** (presence + queue check), shortcut into Settings
- **Queue & Recent Prints**: Queued / Printing... / Completed / Failed, timestamp, qty; per row **Reprint** and **Edit & Print**
- Link to full **History**

**Edit mode (`E`) - job overrides**

- Toggle on the Print page; globally **Left Alt+E**, or bare **E** when HUD lock is on
- Opens **Print Overrides** for **Variable** fields only (expiry, batch, weight, etc. - whatever you defined as Variable)
- **Dynamic** fields are not edited here; they are computed at print time
- Optional **Save overrides to label** writes values back to the catalog; otherwise changes apply to this job only

**Background HUD (`B`)**

- **Background HUD** collapses the window to a frameless always-on-top widget; **Full window** restores it
- Global scanner wedge capture while HUD is active (digits do not land in other apps)
- Shows Edit [E] state, copy count, live status (ready / printing / printed / error)
- Lock on the widget: bare `E` / `B` system-wide; without lock use Left Alt+E / Left Alt+B
- With Edit on, a scan opens the overrides dialog, then returns to the HUD after print

**Print engines** (auto from printer name)

- **ZPL (Thermal)** - Zebra-class path; same raster as preview/PDF so Polish characters and spacing match 1:1
- **Windows Driver / Graphics** - office/inkjet via the Windows driver (A4, A6, etc.)

![Print](Docs/images/print.png)
![Print HUD](Docs/images/print-hud.png)

### History

- One JSON file per day; UI shows **local** time (files store UTC)
- Columns: when, barcode, product, qty, status, error (localized)
- **Clear history** removes all history files (confirm dialog)
- Dropping files older than N days is under **Settings → Data**, not on this screen

![History](Docs/images/history.png)

### Templates

A template is the field schema + shared layout for every label of that type. Product screens are not hard-coded - they come from the template.

**Overview**

- Template list + large live layout preview
- **Add template**, **Edit**, **Clone**, **Delete**
- Deleting a template can also delete every linked label (count shown in a red-warning confirm)

![Templates](Docs/images/templates.png)

**Field roles**

| Role | What it does |
|------|----------------|
| **Label** | Value stored on each product; edited in Labels |
| **Constant** | Fixed value on the template; same for every product of that type |
| **Variable** | Asked in Print Edit mode (`E`) at print time |
| **Dynamic** | Rule evaluated at print; **Set** opens the rule editor |

System fields **barcode** and **name** cannot be deleted. Template **Id** is a numeric string (`1`, `2`, …).

**Dynamic rules**

- Random text from a list
- Current date (format string, e.g. `dd.MM.yyyy`)
- Offset date (+/- days / months / years)
- Random date in a range
- Custom pattern with tokens: `{today:format}`, `{date:+30d:format}`, `{random:A|B}`, `{rand_num:100..999}`
- Live preview + re-roll in the rule dialog

**Rich text** on Label / Constant / Variable: bold `**` / italic `*` / underline `__` / newlines via the format editor. Markdown is rendered in preview and PDF; raw markers are not printed on thermal output.

Right-hand tips on the fields screen explain each role while you edit.

![Template fields](Docs/images/template-fields.png)

**Create template wizard (3 steps)**

1. **Fields** - name, fields, constants, dynamics  
2. **Sample label** - first product for live preview (or skip)  
3. **Layout** - design with preview fed from the sample  

Step badges (**Step 1 / 2 / 3**) and tip panels guide the flow.

**Layout editor** (from Edit - not a separate sidebar item)

- Structure tree: Layout → rows (1-4 columns) → fields; add / move / delete
- Empty layout: accent on the Layout panel + MiniTip; primary **Add row** in the sticky bottom actions
- After rows exist: MiniTips for click-to-edit on structure and preview
- Guidance card **Step 1 → 2 → 3**: select level → tune geometry → verify preview and save
- Layout / row / field inspectors share the same control order (margins first, then geometry, then content, then edit actions)
- Margins per side; width in % of label; height in mm; gaps accept decimals (`0.5` / `0,5`)
- Auto height (fits content without phantom blank lines); optional row dividers (stroke, width)
- Column layout: Fill / Start / Center / End / Space between / around / evenly
- Vertical content on the label: Top / Middle / Bottom / Space between / around / evenly (identical in preview, print, PDF)
- Text: Windows font family, size (pt), B/I/U, H/V align
- Optional **Show prefix** with independent font/style, optional `:`, prefix on its own line
- Barcode element: optional human-readable digits under the bars
- Preview data: sample values or pick a real label (filter, sort Name/Barcode, paging, Enter/Esc)
- Label size (mm + DPI) under preview → **Change label size in Settings**
- Bottom bar: **Back**, **Edit fields in template**, **Export PDF**, **Save layout** (dimmed until dirty; unsaved hint)

![Layout editor](Docs/images/layout-editor.png)

### Labels

Product catalog for all templates.

- Left filter: **All templates** or one template (with counts)
- Search: Id, barcode, name, template name
- Grid: Id, Barcode, Name, Template
- Toolbar: **Print** (1 copy), **Download PDF** (true-scale at Settings size/DPI), **Add**, **Import**, **Edit**, **Clone**, **Delete**
- Add/Edit: choose template (fields refresh to match), barcode, name, formatted field editors

![Labels](Docs/images/labels.png)

### Import

Batch import built for messy real files (CSV / XLSX / XLSM / XLS), not only clean tables.

**Step 1 - Template and file**

- Pick target template and browse a file
- Encoding / delimiter / row-count detection
- Built-in **rule examples** dialog (HTML composition extract, strip name prefix, fixed value for all rows, EAN from file, text between markers)

**Step 2 - Mapping and Smart Text Extractor**

Per template field:

| Rule | Use |
|------|-----|
| Entire value from file | Trimmed cell as-is |
| Manual fixed value for all | Same value on every row (e.g. `50g`) without a column |
| Text after phrase | Everything after a marker (e.g. after `Ingredients:`) |
| Text between markers | Between start and end markers |
| Remove prefix | Strip a leading phrase from names |
| Limit to word count | First N words (with optional skip) |
| Regex | Pattern with capturing group `(?<val>...)` |
| Fallback default | Used when the cell is empty |

Also:

- Auto-match common column names (EAN, Name, Composition, …)
- Template **constants** shown as fixed (not mapped from file)
- HTML cleanup / entity decoding when extracting from rich cells
- Duplicate policy: **Update** existing / **Skip** existing / **Abort** on duplicate
- Live preview of the first 5 rows (barcode, name, custom fields, Valid/Error)
- **View Fields** inspector for the full extracted object on a preview row

**Step 3 - Run and report**

- Progress with row counters; **Cancel import**
- Summary: New / Updated / Skipped / Errors
- Detailed per-row log; **Export log…**; **Import another file** or **Go to labels list**

![Import step 1](Docs/images/import-first-step.png)
![Import mapping](Docs/images/import-mapping.png)
![Import report](Docs/images/import-report.png)

### Settings

Left tabs; **About** always on the right.

| Tab | Contents |
|-----|----------|
| **Printer & label** | Printer list; engine / online status / active size card; size presets or custom W×H mm; DPI; add/remove custom sizes; **Test print** |
| **Appearance** | Theme **Auto / Light / Dark**; Auto light-theme hours; language EN/PL (layout preview follows theme) |
| **Input** | Barcode input Scanner (HID) vs Keyboard; default copies |
| **Data** | History retention (days); storage selector: **Local files** (active) and **Database (coming soon)** shown but disabled - DB provider is a planned next step behind the same repository interfaces; data folder path; **Cleanup older than retention** |

**About:** version, author, contact, GitHub, MIT; **What's new** / **View license** / **Security policy** open Help.

Footer: **Save settings** on every tab.

![Settings](Docs/images/settings.png)

### Help

| Tab | Contents |
|-----|----------|
| **User Guide** | Master-detail: searchable topic list + steps, shortcuts, tips |
| **What's New** | Operator-facing release highlights |
| **Devlog** | Full technical changelog |
| **Security** | Local data / reporting policy |
| **License** | MIT |

Guide topics cover print, HUD, labels, templates, field roles, layout designer, import, history, and settings.

![Help](Docs/images/help.png)

### Guidance UI (across the app)

Not a separate nav item - built into the screens:

- **TipGuidePanel** - titled tip cards with **Step 1 / 2 / 3** badges (template wizard, layout structure, import, etc.)
- **MiniTip** - short inline hints (structure tree, empty layout, preview click-to-edit)
- Role explanations on the template fields rail
- Shared bottom status line for success/errors (auto-hide); confirmations for delete / clone / clear / retention cleanup

---

## Requirements

- Windows 10/11 x64
- Release zip: self-contained (no separate .NET install)
- From source: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

---

## Build from source

```bash
dotnet restore LabelDesk.slnx
dotnet build LabelDesk.slnx -c Release
dotnet test LabelDesk.slnx -c Release
dotnet run --project src/LabelDesk
```

Self-contained publish (same shape as a Release asset):

```bash
dotnet publish src/LabelDesk/LabelDesk.csproj -c Release -r win-x64 --self-contained true -o artifacts/LabelDesk-win-x64
```

Run `artifacts/LabelDesk-win-x64/LabelDesk.exe`.

---

## Project layout

```
src/LabelDesk/          WPF app (MVVM + DI)
  Models/               Products, templates, layout, Result
  Services/             Repos, print pipeline, import extractors, i18n, help
  Printing/             RAW/ZPL and Windows print paths
  ViewModels/           Page VMs (large ones split into partials)
  Views/ Themes/        UI + shared design tokens
  Controls/             TipGuidePanel, MiniTip, field editors
  Localization/         EN/PL strings per UI area
  HelpContent/          What's New + guide topics (JSON)
tests/LabelDesk.Tests/  xUnit + FluentAssertions
Docs/                   Guides, architecture, data, testing, changelog
```

CI (GitHub Actions): restore / build / test on `windows-latest` with .NET 10.

Expected failures use `Result` (no crash-happy operator paths). Storage is behind interfaces (`IProductRepository`, …) so a future DB provider can plug in without rewriting UI.

---

## Tests

Automated coverage on the critical core:

- barcode helpers / geometry
- ZPL graphic encoding (`^GFA`) and render pipeline
- JSON product repository
- import parsers and text extractors
- history retention cleanup
- Help content loading
- selected ViewModel smoke tests

UI chrome and full spooler E2E stay mostly manual - [Docs/TESTING.md](Docs/TESTING.md).

```bash
dotnet test LabelDesk.slnx
```

---

## Docs

| Doc | Purpose |
|-----|---------|
| [USER_GUIDE.en.md](Docs/USER_GUIDE.en.md) / [pl](Docs/USER_GUIDE.pl.md) | Operators |
| [ARCHITECTURE.md](Docs/ARCHITECTURE.md) | App shape |
| [DATA.md](Docs/DATA.md) | On-disk layout |
| [TESTING.md](Docs/TESTING.md) | Auto + manual checks |
| [CHANGELOG.md](Docs/CHANGELOG.md) | Devlog |
| [SECURITY.md](SECURITY.md) | Vulnerability reporting |
| [CONTRIBUTING.md](CONTRIBUTING.md) | PR expectations |

In-app Help reads the same markdown from `Docs/` (copied to output).

---

## License

MIT - see [LICENSE](LICENSE).

Copyright (c) 2026 Mateusz Gadomski.

Redistribution (source or binary) must keep the copyright notice and MIT text. Settings → About lists author, email, and this repository.
