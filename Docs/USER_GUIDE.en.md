# LabelDesk User Guide

LabelDesk prints product labels to Zebra-compatible printers using local JSON data.

## Quick start

1. Open **Settings** and select your printer. The app automatically detects the print engine (ZPL for thermal label printers or Windows Driver / Graphics for standard office printers such as Epson, HP, Canon across any A4/A6 paper size). Thermal jobs use the same image as preview/PDF, so Polish characters and spacing stay 1:1 on the label.
2. Confirm label size (default 100x100 mm @ 203 DPI). Presets include common shop sizes such as 40x30, 58x60, 100x150 mm, plus Custom.
3. Choose **Barcode input**: Scanner (HID) or Keyboard.
4. Go to **Print**, scan or type a barcode, then Enter or **Print**.
5. Sample product barcode: `5901234567893` (Earl Grey / Tea).

## Print

- The primary print hub is centered in the workspace, offering an intuitive and focused interface for operators.
- The barcode field always shows its placeholder ("Scan label barcode" / "Enter label barcode") until text is typed - it stays visible even when the field has focus. The field border highlights in accent color on focus.
- Input mode is shown as a clean text label "Mode: Scanner" or "Mode: Keyboard" next to the title (no bordered pill).
- **Enter** submits the barcode field and dispatches the job to the printer.
- Integrated on the right side of the barcode input is the **[E] Edit Mode** toggle. Clicking it (or pressing **E** on the keyboard) turns the button blue and enables variable editing before printing (opens modal for expiry, batch, weight, etc.).
- Positioned below is a dedicated copy count bar: stepper `[-]` `[+]`, direct input box, quick presets (1, 5, 10, 25, 50), and default quantity save option. After a successful print, quantity resets to 1.
- The bottom bar shows the currently selected printer with a **Test print** button (with full verification of presence and queue state) and a direct link to **Settings**.
- **Background HUD Mode (Key B)**:
  - Pressing the **B** key (or clicking the **Background HUD (B)** button in the header) collapses the window into a frameless, transparent floating on-top mini widget (Always on Top) positioned in the corner without standard Windows borders, keeping movie/video playback completely unobscured.
  - **Background Barcode Scanning**: physical barcode scanner wedge input is automatically captured globally in the background, printing labels immediately without typing digits into active browser or player windows.
  - **Global Shortcuts & Key Lock**:
    - `Ctrl+E` toggles edit mode and `Ctrl+B` restores full window from anywhere across Windows.
    - The `[ 🔒 Lock ]` button on the widget enables single-key `E` and `B` presses globally without needing Ctrl.
  - The floating widget can be freely grabbed and repositioned anywhere on the screen.
  - Displays the current **Edit Mode [E]** toggle state, copy count, restore window button (**B**), and a sharp live status log line (green checkmark for successful prints with product name and EAN, red for errors).
  - When in edit mode (`E`), scanning a barcode automatically brings up the variable editor modal, returning to the floating HUD once printed.
- **Queue & Recent Prints**: Displays live recent print jobs with statuses (**Printing...**, **Completed**, **Failed**, **Queued**), exact timestamp, and copy count. Each job item features **Reprint** (instant 1-click reprint keeping all parameters) and **Edit & Print** (opens variable editor prefilled with that job's data).

## Labels

In navigation: **Manage** -> **Labels**. Left panel lists **All types** and each product type (with counts). Select a type to filter the grid.
The data table displays columns: **Id** (1, 2, 3...), **Barcode**, **Name**, and **Template**.
The search box supports immediate filtering by **Id** number, barcode, product name, and template name.

The top toolbar is organized into clean functional groups:

- **Print**: Immediately sends the selected label to the active printer (1 copy).
- **Download PDF**: Generates and saves the label as a 1:1 true-scale PDF file using configured dimensions.
- **Add**: Opens the new product modal. Allows selecting any template from a dropdown list - changing the template dynamically refreshes the form fields to match the chosen type.
- **Import**: Direct shortcut to the batch label import wizard from external files.
- **Clone**: Clones the selected label with a new barcode, `(copy)` suffix in name, and all copied field values.
- **Edit** and **Delete**: Modify product field values or delete the selected product from the catalog.

## Label import (CSV, XLSX, XLSM)

In navigation: **App** -> **Import** (or click **Import** in the Labels toolbar).

3-step smart batch import wizard:

1. **Select template and source file**:
   - Pick the destination template (e.g. Tea, Coffee) and a source data file (`.csv`, `.xlsx`, `.xlsm`, `.xls`).
   - The app automatically detects character encoding, column delimiters, and data row count.
   - CSV encoding: UTF-8 (with or without BOM), UTF-16 with BOM, and Windows-1250 (Excel "CSV" on Polish Windows) are read correctly, so Polish letters stay intact.
2. **Column mapping and smart extraction rules (Smart Text Extractor)**:
   - Match file columns to template fields (with automatic matching for common names like EAN, Name, Composition).
   - Configure text transformation rules:
     - **Entire value from file**: extracts the full trimmed cell content.
     - **Manual fixed value for all**: enter a fixed manual value (e.g. `50g` or `Poland`) applied to all imported labels without needing a column in the file.
     - **After text**: extracts everything after a given phrase (e.g. `Ingredients:`).
     - **Between texts**: extracts text between two markers (e.g. from `Ingredients:` to `Origin:`).
     - **Remove prefix**: removes unnecessary leading phrases from product names (e.g. `Black Tea `).
     - **Limit word count**: takes a maximum number of words following the matched phrase.
     - **Regex pattern**: advanced extraction with capturing group `(?<val>...)`.
     - **Fallback default**: value inserted when the cell in the file is blank.
   - **Live Preview**: immediate real-time preview of the first 5 rows after rule transformations with barcode and name validity checks, plus a **View Fields** button opening the full object inspector for all extracted fields.
   - **Duplicate policy**: select how to handle existing barcodes (Update existing / Skip existing / Abort on duplicate).
3. **Execution and operation report**:
   - Progress bar with real-time row counters and cancellation support.
   - Summary card (New added, Updated, Skipped, Errors) and detailed row-by-row operation log with text file export.

## Label templates (fields and layout)

In navigation: **Manage** -> **Templates**.

**Label templates** shows a type list and a large layout preview. Primary action is **Edit**. **Add** / **Clone** / **Delete** manage entries. Deleting a template permanently removes the template and all products and labels assigned to it, clearly highlighted in red in the confirmation modal along with the count of affected products.

Page chrome (same across the app): title + description at the top; **Back**, status, and primary actions on the **bottom bar**.
Confirmations and errors are shown in that bottom status line next to actions (not inside page panels).
Status messages auto-hide after a short time: success around 4 seconds, errors around 9 seconds.

- **Edit fields** - from Label editor use **Edit fields in template** (or **Back to field editing** while creating a template) next to **Download PDF** in the bottom bar. Navigating to fields automatically saves any pending layout changes to prevent data loss. The template name, ID, system fields notice, and **Add field** button are permanently pinned at the top, while the entire remaining vertical height is dedicated to scrolling the fields list. The **System field** note is positioned neatly below the key input for perfectly aligned columns and identical header heights. The right sidebar includes a vertical guide explaining the field roles: **Label** (value edited in the product list), **Constant** (fixed template value), **Variable** (dynamic value changed at quick print), and **Dynamic** (automatic rule-generated value evaluated at print time). Dynamic fields are omitted from pre-print quick edit dialogs. Clicking the **Rule...** button opens the dedicated rule configuration modal with live preview and re-roll button:
  - **Random text from list** - picks randomly from a configured list of phrases or greetings.
  - **Current date** - dynamically formats today's date at print time (e.g. `dd.MM.yyyy`, `yyyy-MM-dd`).
  - **Offset date** - calculates future or past dates with configurable offsets in days, months, or years (e.g. today + 30 days, + 6 months).
  - **Random date in range** - generates random dates within bounds from today (e.g. +1 to +4 months, day 1 to 28).
  - **Custom pattern with tokens** - evaluates template strings containing tokens (`{today:format}`, `{date:+30d:format}`, `{random:A|B}`, `{rand_num:100..999}`).
    Constant values, product fields, and variable print fields feature a mini rich text editor with quick formatting buttons (Bold `**`, Italic `*`, Underline `__`, Newline `↵`) and multiline editing. Keys `barcode` and `name` cannot be deleted. Type **Id** is a numeric string (`1`, `2`, …), not derived from the name. Bottom bar: **Back** and **Continue** (saves fields and transitions to layout editor).
- **Add type** - 3-step creation wizard:
  1. **Step 1: Fields** - configure template name, fields, and constants.
  2. **Step 2: Sample product** - create the first product for this template, automatically linked as the live preview sample (can also be skipped).
  3. **Step 3: Layout** - design the label layout with live preview populated from the newly created sample product.
- **Edit layout** - **Structure** tree: Layout card contains row cards; rows contain fields. Titles are centered, and newly added elements and rows default to centered alignment both horizontally and vertically (with label prefix disabled by default). A short MiniTip under Structure after rows exist: click a row or field to edit. When the layout is empty, the right **Layout** panel title is accent-colored with a MiniTip, and primary **Add row** is in the sticky bottom action panel (same place as row/field move/delete). In **Field**, field key is the first control. Preview also uses MiniTip for click-to-edit, row setup, and a notice that template layout editing configures the common layout for all labels of this template. Under the preview: current label size (mm + DPI), then **Change label size in Settings** (Settings opens Printer & label). Layout margins are per side (top/bottom/left/right); dashed content boundary sits outside the fields. **Vertical alignment** (Top / Middle / Bottom / Space between / Space around / Space evenly) automatically balances the row stack within the content band - identical in preview, print, and PDF. Rows support 1-4 columns; each row has separate **Row margins (%)** (2x2: top/bottom/left/right) calculated as % of the label content area (ensuring uniform, consistent margins across rows of differing heights), an **Automatic height (Auto)** option with precise real line fitting without extra phantom blank rows, **Width (%)** (default 100), **Row alignment** (Left/Center/Right), **Column layout** (Fill / Start / Center / End / Space between / around / evenly), and **Row dividers** (optional decorative horizontal line above and/or below the row with fine 0.5 pt stroke, centered 80% partial width, and full width/thickness adjustability). Each field has **Width (% of row)** (0 = auto); with multiple fields, widths are limited so they do not overlap. For a text field: Windows font family (Arial, Calibri, … - preview uses the real face; printer uses scalable ZPL), size (pt) with max-fit hint, bold / italic / underline, plus **Horizontal** (Left/Center/Right) and **Vertical** (Top/Middle/Bottom) alignment directly in the text formatting block; **Show prefix** (off by default) can now control optional ':' separator, prefix-on-new-line, and fully independent prefix styling (font family, size, bold, italic, underline). Markdown formatting in field text (`**bold**`, `*italic*`, `__underline__`) is cleanly parsed into actual typography in preview, PDF exports, and stripped for physical ZPL prints without printing raw asterisks. Preview geometry matches 1:1 with PDF exports. Right **Edit** panel: on Layout selection use **Add row**; for a row: width/alignment/column layout, row dividers, move/delete and column count; for a field: move/delete and field props. Bottom bar: **Download PDF** (1:1 label page at Settings size/DPI, opens after save), **Save layout** dimmed until dirty; unsaved tip **Unsaved changes** beside it, and success/error messages in the shared bottom status line. **Back** discards dirty.
- New-template onboarding: Step 1 of 3 (Fields), Step 2 of 3 (Sample product), Step 3 of 3 (Layout) with live preview data. Preview data also automatically defaults to the template's product during future editing.
- The separate helper note below italic styling was removed from the field editor to keep the panel cleaner.
- Margin inputs in Layout and Field sections use compact 2x2 groups (Top/Bottom/Left/Right) for faster editing.
- Layout, Row, and Field inspector sections follow a consistent card order and placement pattern, so matching controls stay in predictable positions.
- The Field width input no longer shows an extra hint line; Show prefix now avoids duplicate prefixes when the value already starts with the field label.
- In the Field inspector, key selection is selector-only, style toggles are compact B/I/U icon buttons with tooltips, and Show prefix is placed on its own line.
- Extra inspector sub-headings (Element margin / Size and alignment / Edit) were removed to keep section hierarchy consistent.
- Under the preview, you can choose the preview data source from a popup: default sample values or a real product from the selected type. Filtering lives inside the popup, above the picker controls. The picker supports sorting (Name/Barcode), paging for long lists, Enter to confirm, and Esc to close. The same selected values are used by **Download PDF**.
- Preview data filtering is now inside the popup, so typing filters immediately without shrinking the label preview.
- The search field now includes an in-input placeholder, and the sort row shows a live results counter while filtering.
- The picker confirmation action now uses **Accept selection** for clearer intent after choosing an item.
- The preview data block is visually separated from the label-size settings hint for easier scanning.
- Row/field edit actions are now in a sticky bottom action card outside the inspector scroll.
- When the preview-source picker is open, the popup stays outside the preview column, so the label preview keeps its full height.
- In Layout editor, selecting a row or field in Structure/preview no longer changes card or slot size; selection and hover use subtle, aligned fade timing/easing so feedback stays stable and visually consistent.
- In Layout editor, the Structure section now has a dedicated guidance card with explicit **Step 1/2/3** badges (select level -> tune geometry -> verify preview and save).
- In dark theme, hover contrast for Structure/preview selection targets is tuned to keep active-state readability on par with light theme.
- Show prefix now avoids duplicate labels for more real-world forms (for example `Label: value`, `Label： value`, `Label - value`, and values that are already just `Label`).
- In field text formatting, prefix can be rendered on a separate line, can optionally include `:`, and can use its own font family, size, bold, italic, and underline independently from the value text. Layout B/I/U toggles (text and prefix) print the same way as markdown formatting in field values, including fonts without a separate Bold face.
- When **Show barcode text** is on, the digits under the bars are sized for readable thermal print (same on preview and PDF).
- Layout **Row gap** / **Column gap** (and per-row gap) accept decimals such as `0,5` or `1.5`.
- **Show prefix** sits below the standard text settings, and advanced prefix options are shown in a separate framed block for clearer scanning.

## History

Each day writes one history JSON file. The History screen shows local time (files still store UTC).
**Clear history** removes all history files. In Settings you can delete only files older than the retention period.
Failed jobs store error keys; the UI shows them in the current language.

## Settings and themes

Settings use a two-column layout. Left tabs: **Printer & label**, Appearance, Input, Data. Right column: **About** (version, author Mateusz Gadomski, contact email, GitHub repo, What's new / License / Security), centered in the column. Shared page spacing keeps clear air above footer actions (**Save settings**, **Test print**, etc.).
Settings and Help tabs use a flatter, borderless visual style; selected tabs use dedicated theme colors (fill/text/underline) to keep contrast readable in both light and dark themes.
The Settings step guidance card was removed, so the right column now keeps only **About** and related links.
Step cards use a shared row layout and fixed badge width, so guided lists align consistently across Templates, Label editor, and Settings.
Theme Auto/Light/Dark uses shared design tokens (Accent selection for nav/tabs/lists). Layout preview follows the theme. Inputs share control height.
**Barcode input** chooses Scanner vs Keyboard on Print.

## Help

The **Help** module uses an interactive Master-Detail layout inspired by the import instructions wizard:

- **User Guide**: The left column lists 9 categorized topics with real-time search filtering. The right column displays a structured guide card with feature summaries, step-by-step points, a keyboard shortcuts reference table, and operator best practice tips.
- **What's New**: Operator-friendly release highlights focusing on user benefits, new features, and practical instructions on how to use them.
- **Devlog**: Complete chronological technical changelog (timeline of releases, engine refactoring, API, architecture, and bugfixes).
- **Security & License**: Clear privacy policies regarding local file storage (no cloud or telemetry, 100% offline privacy) and open software license terms.

## Data location

`%LocalAppData%\LabelDesk\Data`
