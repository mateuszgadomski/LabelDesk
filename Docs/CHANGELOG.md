# Changelog

## 1.0.2 - 2026-12-16

- Import: CSV files without a BOM saved as Windows-1250 (e.g. Excel on Polish Windows) now keep Polish letters (ą, ć, ę, ł, ń, ó, ś, ź, ż) instead of turning them into `�`
- Import: CSV text is decoded as strict UTF-8 first and falls back to Windows-1250 only when the bytes are not valid UTF-8; UTF-16 BE with BOM is also recognized
- Layout editor: percent and font size inputs accept both comma and dot decimals (`12,5` / `12.5`) regardless of Windows regional settings

## 1.0.1 - 2026-08-26

- Import: wizard, mapping UI, preview grids, and rule examples follow the selected UI language (EN/PL)
- Import: extraction tutorial scenarios and labels load from localization instead of hardcoded Polish text
- Import: preview source badges and export report text use the active language

## 1.0.0 - 2026-08-25

- **First full public release** of LabelDesk
- Help: guide topics and What's New load from `HelpContent/{en|pl}/*.json` (`HelpContentService` is a thin cached loader with EN fallback)
- Layout editor: content vertical modes (`Space evenly` / `Space between` / `Space around`) persist correctly when reopening a template
- Layout editor: `LayoutEditorViewModel` split into concern partials (Localization, Selection, Inspector, Persistence, Structure, Preview) plus `LayoutPercentParsing` helper
- Maintainability: `TypesViewModel` / `HelpViewModel` split into concern partials; `LabelLayout` / `LayoutRow` / `LayoutElement` into separate model files; Help markdown rendering in `HelpMarkdownRenderer`
- UI: scrollbars are a bit wider (track ~10px) so they are easier to grab

## 0.4.0 - 2026-08-25

- Fields & Templates: `Dynamic` field role with `DynamicFieldService` (dates, offsets, random text/patterns) and `DynamicFieldEditorDialog`
- Help Hub: Master-Detail guide, operator What's New, and technical Devlog
- Themes & UI: softer primary accent `#2B88D8` in light and dark themes
- Layout Designer: centered defaults for new rows/fields, optional row dividers, vertical distribution modes (`Space between` / `around` / `evenly`, Top / Middle / Bottom), content-relative row margins, Auto height without phantom blank lines
- Printing: thermal labels use the same WPF raster as preview/PDF (`^GFA`) for 1:1 Polish glyphs and spacing; text ZPL fallback uses UTF-8 (`^CI28`)
- Layout print/PDF: Bold / Italic from the template editor embolden correctly for fonts without a dedicated Bold face
- Barcode: larger semi-bold human-readable digits under the bars (shared `BarcodeGeometry` HRI sizing)
- Layout editor: row/column/per-row gaps accept decimals (e.g. `0,5` / `1.5`)
- Printing / Import: Dynamic fields skipped in quick edit and column mapping; evaluated values recorded in print history

## 0.3.1 - 2026-08-11

- Printing: introduced frameless transparent floating HUD overlay (`CompactHudWindow`) removing standard Windows title bar and avoiding obscuring video content
- Printing: added low-level global keyboard hook (`GlobalKeyboardHookService`) capturing rapid-fire barcode scanner wedge bursts in the background without typing into active browser windows
- Printing: added Lock toggle `[ 🔒 Lock ]` on the HUD widget enabling single-key `E` and `B` global shortcuts alongside `Ctrl+E` / `Ctrl+B`
- Printing: fixed print log clipping in compact mode, ensuring full height and sharp live status visibility (green success badge with product name and EAN or red on error)
- Printing: integrated seamless transition to variable edit dialog (`E`) with automatic return to background HUD after print confirmation
- Import: added full label object inspection modal ("View Fields" button in sample preview grid) displaying all extracted keys, values, and extraction sources
- Import: streamlined Step 2 top summary bar (removed duplicate guide button, consolidating into the dedicated guidance banner)
- Quality: ensured strict plain ASCII hyphen `-` usage across all UI surfaces and documentation

## 0.3.0 - 2026-07-28

- Import: implemented batch product and label import module supporting CSV and Excel files (.xlsx, .xlsm, .xls)
- Import: added RFC-4180 multiline CSV document parser, resolving line split issues on multiline HTML descriptions
- Import: introduced automatic HTML cleaning and entity decoding (`<p>`, `<strong>`, `<span>`, `&nbsp;`) during text and ingredient extraction
- Import: introduced Smart Text Extractor rule engine supporting manual values for all rows, after phrase, between markers, remove prefix, word limit, regex, and default fallbacks
- Import: excluded and protected template constant fields (TypeConstant) from file import with an informative locked constant banner
- Import: added interactive Tutorial and Examples guide dialog ("Instructions and examples" button) with real-world tea and product extraction patterns
- Import: added real-time Live Preview on file samples with instantaneous barcode and name validation
- Import: added configurable duplicate barcode handling strategy (update / skip / abort on duplicate)
- Import: integrated real-time progress bar, summary metrics card, and detailed row operation log with text export
- UI: implemented global placeholder watermark mechanism across all text inputs (e.g. "Search by Id, barcode, name..." with search icon)
- Labels: optimized top toolbar layout – replaced separate search button with responsive icon search input, completely preventing button clipping
- Navigation: moved "Import" item to App section in the sidebar and added direct "Import" shortcut on the labels toolbar

## 0.2.18 - 2026-07-14

- Labels: added quick Print and Download PDF export actions on the top toolbar
- Labels: structured toolbar with clean visual separation between output actions (Print / Download PDF) and management actions (Add / Edit / Clone / Delete)
- Templates: standardized tip cards above the layout preview to stretch to full card width, eliminating width jumps during selection changes
- Templates: placed "System field" caption on a dedicated sub-line beneath the key input for flawless vertical column alignment
- Templates: pinned template name, ID, notice, and Add Field button permanently at the top of the Fields editor, moving the field roles guide into the right sidebar to maximize vertical list space
- Templates: unified all tip banners using the standard MiniTip component with "Tip:" header and clean Markdown emphasis formatting
- Templates: fixed action column width in the fields list, ensuring exact pixel-matched input widths across both system and regular fields
- Print: centered and refined the print dashboard card proportions with a fixed-height queue container, completely eliminating layout shifting when new prints are added to session history

## 0.2.17 - 2026-06-30

- Print: automatic printer engine adaptation - sends native ZPL to thermal label printers and high-res vector graphics to office/standard printers (Epson, HP, Canon, A4, A6, PDF)
- Print: added silent document and vector label rendering pipeline via Windows PrintQueue and XpsDocumentWriter
- Print: integrated the Edit Mode [E] toggle directly on the right side of the hero barcode input field with clear accent active state
- Print: streamlined the copy count bar with dedicated space for quantity stepper, quick presets (1, 5, 10, 25, 50), and default copy save
- Print: added responsive outer viewport scrolling and direct mouse-wheel handling on recent prints queue to ensure zero clipping on all display scalings and resolutions
- Settings: normalized technical info card with uniform columns, device status, active size, and fixed-width alignment
- Settings: expanded label presets with categorized options for Thermal Rolls vs Standard Sheets (Epson / A4 / A6)
- Print: test print seamlessly supports both thermal ZPL printers and standard office/inkjet printers

## 0.2.16 - 2026-06-18

- Layout: fixed AutoHeight row toggle persistence so the auto-height state and row margins are reliably saved and restored
- Layout: auto row height now accurately calculates multi-line text bounds and text-wrapped lines from sample product data
- Layout: corrected element margin scaling in auto-height calculation to scale with slot height rather than total label height
- Layout: aligned single-line max font size hint ("Max fitting in one line: X pt") with line wrapping metrics for full consistency
- Layout: centralized object cloning across LabelLayout, LayoutRow, and LayoutElement to ensure no properties are lost
- Print: highlighted Edit Mode [E] toggle card with prominent visual states (ON / OFF) and keyboard shortcut feedback
- Print: stabilized workspace layout by removing outer window scroll and fixing the session queue in a dedicated scroll container
- Print: native Win32 WorkOffline inspection reliably detects unplugged USB printers and blocks ghost jobs in spooler

## 0.2.15 - 2026-06-04

- Print: added live Queue and Recent Prints section with real-time observable status badges (Printing, Completed, Failed, Queued)
- Print: printer status dot now reflects live readiness (green when ready, red with error/offline warning)
- Print: dedicated scrollable list container for up to 10 recent jobs with direct navigation link to full History
- Print: one-click Reprint and Edit & Print actions directly on recent print queue cards
- Print: test print strictly verifies printer presence, offline status, and queue health with descriptive error feedback
- Print: resolved Quantity input visibility and widened input to comfortably fit 4-digit counts
- Print: barcode print button visibility adapts contextually, hidden in scanner mode and visible in keyboard mode

## 0.2.14 - 2026-05-22

- Print: comprehensive redesign of the main printing workspace eliminating nested box frames for a clean, modern aesthetic
- Print: spotlight hero barcode input bar with integrated action button, barcode glyph, and keyboard return badge
- Print: workflow grid pairing interactive variable edit toggle chip [E] alongside unified quantity stepper and responsive preset chips
- Print: quantity preset chips (1, 5, 10, 25, 50) now highlight dynamically when matching the current copy count
- Print: hardware status strip with real-time status dot indicator (green/red) and direct access to test print and settings
- Print: refreshed modal dialog for variable overrides before printing with clear typography and styled field editors

## 0.2.13 - 2026-05-10

- Layout: default horizontal alignment for newly added elements and rows is now Center
- Layout: added independent per-row margin controls (Top, Bottom, Left, Right) with 2x2 inspector card layout
- Layout: added automatic row height option (Auto) dynamically calculated from element font sizes and row margins
- Layout: row inspector now places Row Name and displayed Field Key at the very top for fast setup
- Layout: adding a new row now intelligently picks the next unused template text field instead of defaulting to barcode
- Layout: added informative MiniTip banner explaining that template layout edits define the shared template layout
- Layout: decoupled prefix font size from field font size in PDF rendering and inspector property synchronization
- PDF: markdown formatting (`**bold**`, `*italic*`, `__underline__`) is now parsed into rich styled spans instead of raw asterisk characters
- ZPL: raw markdown formatting characters are automatically stripped before sending text to physical printers
- PDF & Preview: resolved text clipping and achieved 1:1 pixel/dot alignment parity between canvas preview and PDF exports

## 0.2.12 - 2026-04-28

- Print: barcode input placeholder is now always visible (not hidden on focus) so the field purpose is always clear
- Print: input mode badge replaced with a clean text label ("Tryb: Skaner" / "Tryb: Klawiatura") without a bordered pill
- Print: edit mode row now shows a keyboard key visual [E], highlights in accent color when active, and is fully clickable to toggle
- Print: barcode input border highlights in accent color on focus for clearer focus ring
- Layout: row inspector reorganized - "Ilość kolumn" moved to first position with active column highlighted
- Layout: column justify control is now disabled (grayed out) when the row has only 1 column
- Layout: added navigation hint in row inspector explaining how to click on an element to enter its editor
- Labels: fixed barcode change to correctly delete old storage file when barcode is updated on an existing label
- Dialogs: danger notice in confirmation dialogs replaced with borderless subtle danger background (no AI-slob box border)
- Labels: cloning a label locks the template selector to preserve original template association
- Templates: fixed template deletion to reliably remove templates with 0 products from disk repository and clear draft state
- Templates: fixed sample product wizard step visibility notification so step 2 form and guide panel render immediately

## 0.2.11 - 2026-04-16

- Labels: added sequential Id (1, 2, 3...) column to products table and enabled search/filtering by Id number
- Labels: product creation modal now includes template (product type) dropdown selector that dynamically rebinds fields on selection
- Labels: enabled editing barcode in label editor modal with automatic cleanup of previous barcode storage file
- Labels: added Clone product action to copy label data with unique barcode and copy name suffix
- UI: aligned operator terminology across all UI strings, dialogs, and errors (Type -> Template, Product -> Label)
- Guidance: added FormattedTextHelper to parse markdown bold inlines across all onboarding tips, guides, and mini-tips
- Types: fixed field editor alignment using a two-row grid so system field badges do not displace input controls
- Types: sample product wizard step now initializes realistic default values and uses proper localized field headers
- Guidance: vertical rail tip panels now stretch to full height and center tip items vertically

## 0.2.10 - 2026-04-02

- Print: redesigned primary print page with a focused, centered workspace card and prominent hero barcode scanner input
- Print: added interactive variable edit mode indicator card with status badges, guidance, and toggle via key E
- Print: added quantity stepper with increment/decrement buttons, direct input, and quick copy presets (1, 5, 10, 25, 50)
- Print: added bottom printer status bar showing configured printer with a direct Test print action and settings shortcut
- Printing: enhanced raw printer service to verify print queue existence and handle offline/error states gracefully
- Types: restored vertical step guidance rail in right sidebar during template creation and simplified button label to Next
- Dialogs: removed emoji icons from confirmation modals for a cleaner, modern corporate appearance
- Layout: added contextual guidance hint in element inspector on adjusting parent row height when field text overflows
- Types: deleting a template now cascades to all associated products and displays a prominent red warning banner in the confirmation modal

## 0.2.9 - 2026-03-22

- Types: redesigned template creation into a guided 3-step wizard (Fields -> Sample Product -> Layout) that automatically creates and links a sample product for live preview
- Types: refined field list item container styling to eliminate distracting active selection rings and modernized reorder and delete buttons into uniform 32px controls
- Preview: template layout preview now automatically defaults to the template's first available product for realistic rendering
- Products: enabled FormattedFieldEditor with rich formatting dialog for product name and custom product fields in product creation and editing modals
- Layout: selecting or changing field keys immediately refreshes available fields, element type inspector options, and label preview without requiring re-entry
- Preview: template constants strictly render their configured template values in layout preview instead of sample placeholder defaults
- Dialogs: fixed theme background colors and typography in modal dialogs (RichTextEditorDialog and ConfirmationDialog) to adhere to app theme tokens
- Fields: modernized FormattedFieldEditor with clean single-line preview and unified 32px Format button matching standard inputs
- Formatter: aligned text editor and preview to top-left and updated layout configuration guidance
- Types: locked key and role editing for default system fields (barcode, name) and added guidance explaining that their placement in the label layout is optional
- Dialogs: added reusable modal ConfirmationDialog with clear action descriptions, customizable button text, and danger styling
- Types: added confirmation prompts before deleting a template, cloning a template, or deleting a field
- Products: added confirmation prompt before deleting a product
- Layout: added confirmation prompts before deleting a row or deleting a field from the layout
- History: added confirmation prompts before clearing print history or executing retention cleanup

## 0.2.8 - 2026-03-12

- Guidance: added subtle horizontal divider separating the title and step progress header from the horizontal tip columns below
- Dialogs: added modal RichTextEditorDialog with formatting toolbar, multiline editor, live formatting preview, and layout font configuration guidance
- Layout: added contextual guidance in the field inspector clarifying where content formatting and paragraph line breaks are configured
- Layout: grouped Show prefix checkbox and its detailed settings inside a dedicated card that collapses completely when disabled
- Fields: added rich multiline FormattedFieldEditor with inline formatting toolbar (Bold, Italic, Underline, Newline) for constants, products, and variable fields
- Preview: enhanced layout canvas renderer to parse and display inline Markdown formatting and multiline text
- Print: enabled ZPL soft line breaks and clean text output for multiline formatted fields
- Types: opening the fields editor automatically saves dirty layout drafts so changes are not lost when modifying field definitions

## 0.2.7 - 2026-03-02

- Theme: fixed missing ContentPresenter in ListBoxItem template ensuring template names and label filters render properly
- Guidance: perfected symmetrical horizontal margins and centered vertical divider alignment across all tip banner columns and header badges
- Settings: unified vertical margins, section headers, and element spacing across all tabs to prevent jumping during tab switches
- Theme: unified rounded corner radiuses across list boxes, item selectors, panels, and onboarding banners for visual consistency with buttons
- Tables: centered all column headers and cell values in History and Products DataGrids
- Types: stabilized template list height and consolidated actions (Add, Edit, Clone, Delete) into a clean bottom action panel in the sidebar
- Guidance: added vertical divider between title and step counter badge in horizontal banners
- Navigation: clicking a navigation menu tab resets that area to its stage 1 initial view (e.g. Templates returns to Overview list, Labels closes modal editor)
- Types: saving a layout successfully transitions back to the Templates overview with the saved template selected and previewed

## 0.2.6 - 2026-02-22

- Bootstrap: app launches cleanly with no pre-seeded sample templates or products
- Guidance: step banners show title first on the left, followed by the step progress badge on the right
- Tables: fixed missing column header labels in History and Products DataGrids
- Types: field roles simplified to Product, Variable, and Constant across UI, dropdowns, and guidance panels
- Types: horizontal tip banners feature generous symmetric column spacing, bold section titles, and centered vertical dividers between columns (omitted on the last card)
- Types: Step 2 layout guidance updated to actionable operator steps (create row -> configure row/columns -> configure element -> review preview and save)
- Types: field editor primary action is always Continue, saving field changes and transitioning back to the layout editor
- Types: Add field action moved to the Fields section header; field rows span full width with inline Up/Down/Delete controls
- Layout: unified card padding (12px) and margins across Structure, preview canvas, and inspector panels for consistent bottom and top alignment
- Layout: bottom action panel aligns flush to the bottom of the column and keeps a 10px top margin from the inspector card

## 0.2.5 - 2026-02-15

- Layout: Add row lives in the sticky bottom action panel with row/field move/delete actions
- Types: Step 2 tip banner spans full width; Edit fields moves next to Download PDF (label becomes Back to field editing while creating)
- Layout: Field inspector puts field key first; empty-layout primary Add row lives under blue Layout title with tip on the right (removed Structure primary CTA)
- Types: TipGuidePanel Rail keeps progress/title above the tip list (full width) so Step 1 create tips are readable again; Banner still puts a compact header beside wrapping tips
- Navigation: dark theme no longer leaves section headers black (theme swap keeps Shared styles); section titles use a dedicated brush with a light underline separator
- Layout: reusable MiniTip under Structure - short empty-state hint, then tip to click a row/field to edit; preview tips use the same control
- Types: reusable TipGuidePanel with Rail (side) and Banner (top) layouts; create Step 2 tips sit in a horizontal banner above the editor so the preview stays visible
- Types: Continue into layout now forces a blank layout for the new type (no foreign/seeded rows); create mode shows Step 2 of 2 tips and hides preview-data until editing an existing template
- Types: tip lists use numbered circle markers on new-template onboarding and dash bullets on field tips
- Navigation: sidebar grouped into Printing (Print, History), Manage (Templates, Labels), and App (Settings, Help)
- Types: new template starts with system fields only; **Continue** saves fields and opens a blank layout (no seeded rows)
- Types: create onboarding is a compact Step 1 of 2 panel; primary action is **Continue** / **Kontynuuj**
- Layout: preview data bar compacted to one row (source + choose); popup opens upward; label canvas max raised so the preview stays larger
- Layout: opening Label editor no longer flashes empty structure/preview - skip reload when the type is already loaded, swap rows only after data arrives, and keep canvas size stable between overview and editor
- Types: new-template tips are plain text (no step badges); copy matches fields -> Next: layout -> design -> save layout
- Types: primary action on new template renamed to **Next: layout** / **Dalej: układ**
- Layout: empty layout CTA is a primary **Add row** under Structure; canvas tip points left; after first row a short setup tip appears
- Layout: preview data popup is shorter; Sort/results no longer run together; list combo has an explicit label
- Types: simplified overview actions to a single primary entry to Layout (removed separate Fields entry from overview)
- Types/Layout: added contextual "Edit selected field" action in Layout mode (visible after selecting a field in Structure/preview)
- Types: Add type now opens directly in Layout mode, with field editing reachable from the new contextual action
- Types: new-template guidance card is vertically centered, and its last step now matches the blank-layout save flow
- Settings: removed the right-side step guidance card so Settings only keeps the About column
- Layout: preview data source picker now opens as a popup, giving the label preview more space and avoiding clipped controls
- Types: fixed clipped action buttons in the left panel by switching the bottom action group to a vertical full-width layout
- UX naming: overview call-to-action is now generic "Edit", field action was shortened to "Edit field", editor title is "Label editor", and section title was renamed from "Product types" to "Label templates"
- Layout: when preview source list is open, "Choose from list" is hidden and only the in-panel close action remains visible
- Layout: removed redundant mini prefix preview block from the inspector
- Layout: "Show prefix" is now placed under standard text settings, and advanced prefix options are grouped in a separate framed section
- Layout: unified preview/structure selection visuals so selecting a row or field no longer changes element geometry (no UI jump on selection), added subtle fade transitions, and aligned hover/selection timing/easing across Structure and preview slots
- Layout: tuned hover contrast in dark theme for Structure/preview selection targets, keeping active-state readability consistent with light theme
- Navigation: renamed the left menu category from "Types"/"Typy" to "Templates"/"Szablony" for naming consistency with the Label templates screen
- Layout: improved preview data picker UX - search is now explicit and opens picker on focus, picker panel keeps a fixed width, and confirm action uses "Accept selection"
- Layout: preview data area is now visually separated from the label-size hint block for better scanning
- Layout: row/field edit actions (edit/move/delete) were moved to a sticky bottom action card outside the inspector scroll; "Edit field" appears above delete actions
- Types/Layout: fixed a runtime crash when opening Templates caused by a cross-view binding in the Layout action card
- Types/Layout: replaced context-only "Edit field" in layout mode with a generic "Edit fields" action, so field management is always reachable without requiring a selected field
- Layout: preview data filter now shows an in-input placeholder and a live matched-results counter next to sorting
- UI: refreshed the light-theme accent palette to a stronger enterprise-style blue for clearer primary actions, selections, and focus states
- Types: in Type details removed inline Up/Down/Delete row controls; ordering and delete actions are now guided via Label editor layout actions
- Types: new template flow now starts in Fields with a structured onboarding card (step-by-step tips) and a clear "Continue to layout" action
- UI: introduced shared step-callout styles (badge + body rows) to unify onboarding/tips rhythm across screens
- Layout/Settings/Types: onboarding/help content now uses explicit Step 1/2/3(4) guidance cards for a fully step-based operator flow
- UI: finalized step-card visual rhythm with a shared row style and fixed badge width for cleaner cross-screen alignment
- Help: changelog category prefixes now use the accent color in light theme so they stay readable instead of disappearing into white
- Settings: step guidance cards moved to the right summary column above About for a cleaner primary editing surface
- UI: selected tabs in the light theme now use white text on the blue active background for clearer contrast
- UI: selected tabs in the light theme now use dark text on the blue active background per the latest contrast preference
- Layout: preview data source summary was compacted into a single row so it no longer steals vertical space from the label preview

## 0.2.4 - 2026-02-08

- Layout: preview data chooser was reworked to avoid right-side clipping - selected source is shown on its own line and the list button is full-width below it
- Layout: text fields now support advanced prefix formatting options: optional ':' separator, prefix on a new line, and independent prefix font settings (font family, size, bold, italic, underline)
- Layout: text alignment controls (left/center/right + vertical align) were moved into the text formatting block for clearer editing flow
- Layout: hierarchy cards no longer show extra type/content meta lines under each row/field and now include a usage hint above Structure
- Layout: final prefix editor polish - compact spacing, B/I/U style toggles, and a mini live prefix preview in the inspector
- Layout: mini prefix preview now has stronger contrast in dark theme for better readability of longer values
- Layout: preview source picker now supports sort by Name/Barcode, paging for long lists, and keyboard shortcuts (Enter to confirm, Esc to close)
- Layout: preview data selection no longer shows an always-visible input; source list and filters now open on demand from a dedicated button
- Layout: preview can now use a real product of the selected type (with name/barcode filter) so canvas and PDF reflect real values instead of only static samples
- Layout: Show prefix duplicate detection is now robust for `:`, fullwidth `：`, and dash separators, and also avoids re-prefixing values that already equal the field label
- Layout: removed inconsistent sub-headings in the inspector ("Element margin", "Size and alignment", "Edit") to keep section hierarchy flat and predictable
- Layout: Field key is now selector-only (no free typing in the key input)
- Layout: text style toggles use compact B/I/U icon buttons with tooltips, improving readability in the formatting row
- Layout: Show prefix moved to its own line in the element inspector to prevent wrapping/crowding
- Layout: Size/alignment section now has a dedicated heading for consistency with Element margin
- Layout: removed the hint under Field width (% of row) in the inspector for cleaner editing
- Layout: fixed Show prefix formatting so existing values with spaced/fullwidth separators are not double-prefixed

## 0.2.3 - 2026-02-01

- Layout: Structure tree visual polish (clearer active text/meta, cleaner row/layout card rhythm) for better hierarchy readability
- Layout: inspector cards and field labels now reuse shared styles for spacing/visual rhythm consistency across Layout/Row/Field sections
- Layout: inspector sections for Layout/Row/Field were redesigned into a unified card layout; margin groups come first where applicable, and size/alignment controls follow the same placement pattern across sections
- UI: selected tabs in Settings and Help now use dedicated theme colors (background/text/underline) for stronger contrast in light mode and consistent readability in dark mode
- Help: changelog timeline center line has a bit more side spacing; category prefixes use high-contrast inline text for cleaner alignment in dark theme
- Layout: margin editors were redesigned into compact 2x2 groups (Top/Bottom/Left/Right) for Layout and Field sections
- Layout: removed the italic preview/print note shown under font style checkboxes in the field editor
- UI: tabs in Settings and Help now use a flatter, borderless look; active tab is indicated by subtle fill and accent underline
- Help: markdown renderer now supports inline `**bold**` and `` `code` `` in addition to headings/lists/code blocks
- Help: changelog tab now uses a timeline-style layout with dated releases and grouped entries
- Help: changelog timeline uses a tighter left gutter and highlights entry prefixes like `UI:` and `Help:`
- Process: new user-visible changes are tracked under a new version section instead of appending to the previous release block

## 0.2.2 - 2026-01-25

- Status UI: confirmations/errors are unified to the shared bottom action bar status line; removed duplicate status line inside Layout editor
- Status timing: bottom status auto-hides (success ~4s, error ~9s) and does not reappear unless a new status is emitted
- UI: light theme Accent blue is brighter for better balance with dark body text
- UI: light theme Accent blue softened again; selected/accented controls use dark text for lower contrast strain
- Help: Markdown rendering now keeps clearer heading levels, list spacing, and code blocks in the in-app reader
- Shared page chrome: title/description at top; bottom bar for Back / status / primary actions
- Layout editor: hierarchy Layout > Row > field; ↑↓←→ under preview; add field under preview; optional row name; dirty hint above preview; row gap + column gap
- Settings: two columns; tabs Printer & label / Appearance / Input / Data; About card (author, GitHub placeholder, What's new, license) on the right
- Help: License tab (MIT; EN full text, PL summary + EN body)
- Types: Clone/Delete with icons; field reorder/delete icons on selection; tips always in fields editor
- Layout editor preview uses dedicated theme brushes (Dark no longer falls back to white)
- UI: shared layout spacing tokens (`PagePadding`, `PageFooterGap`, `ColumnGap`, …); more air above footer actions and below page content / About rail; column tiles left-aligned like other fields
- Layout: font family + bold/underline (italic preview-only on most Zebras); preview font scale matches print; max pt hint per field
- Layout: Save layout dimmed until dirty; short unsaved tip (“Unsaved changes”) next to Save
- Settings: About card content centered in its column
- Layout: under the preview, current label size (mm + DPI) plus a Settings link (opens Printer & label)
- Layout: removed long per-side margin hint from the Edit panel
- Layout: alignment combo options localized (Left/Center/Right)
- Layout: text fields can show display-name prefix (`Show prefix`, default on) in preview and print
- Layout: element margins are per side (top/bottom/left/right); removed italic hardware tip
- Layout: font picker uses installed Windows families (Arial, …); preview shows the real face; ZPL still uses scalable ^A0
- Layout: font size typing no longer snaps each keystroke to 6; max-fit uses print row height (with headroom)
- Layout: barcode preview draws real EAN-13/Code128 bars with the same module sizing as ZPL print
- Layout: **Download PDF** exports a true 1:1 label page (Settings size @ DPI) and opens it
- Layout: barcode scales module width to fit side margins (no clip in normal cases)
- Layout: row **Width (%)** + **Row alignment** (Left/Center/Right) so a short row need not stretch full content width
- Layout: row **Column layout** (Fill / Start / Center / End / Space between / around / evenly) distributes columns inside the row band
- Layout: field **Width (% of row)** (0 = auto); multi-field widths clamp so slots cannot overlap
- Layout: field **Horizontal** + **Vertical** alignment (Top/Middle/Bottom) apply in preview, ZPL, and PDF
- Layout: **Content vertical** (Top/Middle/Bottom) packs the whole row stack; preview, ZPL, and PDF share the same Y%
- Layout: Structure uses distinct Layout/Row/Field colors in light and dark; column tiles left-aligned; thinner scrollbar with visible track
- Layout: dashed margin sits outside fields (no cut-through); tip sits directly above the preview canvas
- Layout: dashed margin inset from content increased so it clears field glyphs
- Layout: Structure nests rows inside a Layout card (color frame); Layout title centered; no field-picker on row; Edit actions collapse when unavailable; Add row in Edit panel
- Layout: per-side margins (top/bottom/left/right); up to 4 columns per row
- Layout: structure tree (row cards); tip above preview; Edit actions in right inspector (move/delete/add); dashed margin drawn above fields; Tea seed row names + centered title/producer
- Scrollbars: thin modern track + thumb; visible gutter in light and dark

## 0.2.1 - 2026-01-18

- Types hub: overview with large preview; **Edit fields** / **Edit layout**; localized field roles; numeric type Ids (`1`, `2`, …); Tea keeps Id `Tea`
- Layout: row/column editor (Y%/Height%, 1-3 columns); per-type margin %; draft until **Save layout**; preview uses Settings label size + sample values
- Layout: element margin inside slots; Center/Right alignment in the content area
- Print: visible **Print** button + Enter; Settings **Barcode input** Scanner vs Keyboard
- Inputs: TextBox/ComboBox font and padding fit the 32px control height

## 0.2.0 - 2026-01-10

- Localization moved to `Localization/{en|pl}/*.json` (per UI area); `ErrorKeys` + `UiStatus` for operator errors/status
- Help hub: User guide, Changelog, and Security in one place (EN/PL)
- Manage: type hierarchy sidebar (All types + per-type counts) with search filter
- Print: quantity resets after success; HID scan routes to barcode even from quantity focus; **E** toggles edit mode
- Themes: Fluent dark/light; shared control height; custom scrollbars; danger-colored error status
- Label size presets expanded (including 58x60 and common EU/PL thermal sizes)
- History: clear all on History screen; retention cleanup remains in Settings
- Living docs policy: USER_GUIDE EN/PL + CHANGELOG (+ security/i18n when relevant) with every behavior change

## 0.1.0 - 2026-01-02

- Initial LabelDesk MVP: Tea seed, print pipeline, Manage/Print/History/Types/Layout/Help/Settings
- EN/PL UI strings and user guides
- JSON local storage with Database placeholder in Settings
- Common label size presets + user-defined custom sizes in Settings
- MIT license, CONTRIBUTING, SECURITY, GitHub Actions CI, EditorConfig

