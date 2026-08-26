# LabelDesk

Public-ready Windows desktop app for product labels and ZPL printing. Local JSON by default. Pluggable storage interfaces for a future database provider.

This file is the **shared source of truth** for AI agents (Cursor, VS Code Copilot, and others). Keep `.cursor/rules/labeldesk.mdc` and `.github/copilot-instructions.md` as thin pointers to this file - do not fork the policy.

## Stack

- C# / .NET 10 / WPF / MVVM + DI
- Tests: xUnit + FluentAssertions
- English code/docs; UI EN/PL via localization
- Cursor tooling: DotRush (not Microsoft C# Dev Kit)

## Product

- MVP includes print path, Types panel, and layout editor
- Product types are configuration (fields + layout), not hard-coded UI
- Field roles: Product, PrintVariable, TypeConstant
- Barcode is the primary product key
- Default path: scan -> product -> render ZPL -> printer
- Key E: edit print variables for that job only unless user saves to product
- Label size configurable (mm + DPI); history per day with retention cleanup
- History UI shows local time; storage timestamps stay UTC
- Types hub: Fields | Layout for the selected type (no separate Layout nav); overview + tips on new type
- Print: Enter + Print button; Settings barcode input Scanner vs Keyboard
- Layout width/X in % of label (height in mm); Settings About in right column

## Quality

- Prefer Result for expected failures; never crash operator flows
- No noisy comments; no client brand names in public code
- Unit-test barcode, renderer, JSON repos, history cleanup
- Use plain ASCII hyphen `-` in UI and docs; never em dash `—` (reads as AI slop)

## UI consistency rules (mandatory)

- Reuse shared design tokens and styles from `src/LabelDesk/Themes/*.xaml`; avoid one-off visual variants when an existing style can be used
- Keep common page chrome consistent: header at top, shared bottom bar for Back / status / primary actions
- Keep status and error feedback in the shared bottom status line; do not add duplicate local status lines inside page panels
- Keep action semantics consistent: primary, secondary, ghost, danger button usage must match existing patterns
- In editors with repeated controls (for example Layout/Row/Field), keep a fixed section order and field placement pattern across scopes
- Where margins exist, show margin controls first; then geometry/alignment; then content-specific options; then edit actions
- Prefer introducing/updating shared styles over copying inline spacing/color values across views

## Living documentation (mandatory - every agent, every session)

This policy applies to **every** AI agent and chat: Cursor, VS Code Copilot, new agent, resumed chat, Autopilot, or mid-task handoff. Session history never relaxes it. Docs are part of the deliverable, not a follow-up.

A behavior / UI / data / security / release-note change is **not done** until the matching docs and i18n below are updated in the **same** change.

### Always keep in sync (same session as code)

1. **User guides** - `Docs/USER_GUIDE.en.md` **and** `Docs/USER_GUIDE.pl.md` for any operator-facing behavior or UI change
2. **Changelog / Devlog (all three)** - `Docs/CHANGELOG.md`, `Docs/CHANGELOG.en.md`, `Docs/CHANGELOG.pl.md` for any user-visible or release-worthy change (keep the three aligned; version heading when cutting a release)
   - Changelog entries must be grouped by explicit version and date headings (for example `## 0.2.3 - 2026-08-21`)
   - Keep changelog sections concise and readable (target ~5-8 bullets per release section). When a section accumulates too many changes, cut a new version release heading (bump patch/minor) and bump app version metadata in the same change set
   - When a new release section is created (or promoted as current), always bump app version metadata in the same change set: `src/LabelDesk/LabelDesk.csproj` (`Version`, `AssemblyVersion`, `FileVersion`, `InformationalVersion`) and `src/LabelDesk/AppVersion.cs` (`AppVersion.Display`)
   - Do not append new user-visible changes to an older released section; create/update the current version section for this work
   - Keep version/date headings aligned across all three changelog files
   - If no section exists yet for the current work, create one in all three files before adding bullets
   - Add the same change bullets to all three files (main/EN/PL) in the matching version section
3. **What's New (Co nowego) vs Devlog (Changelog)** - keep both views in sync on release:
   - **Co nowego / What's New** (`src/LabelDesk/HelpContent/{en|pl}/whats-new.json`): Must contain **ALL** versions from `0.1.0` to current, curated exclusively with user-facing highlights (practical operator benefits, non-technical language, and "Jak używać / How to use" instructions). Guide topics live in `src/LabelDesk/HelpContent/{en|pl}/guide-topics.json`. `HelpContentService` only loads these JSON files (no hard-coded content).
   - **Devlog / Changelog** (`Docs/CHANGELOG.md`, `Docs/CHANGELOG.en.md`, `Docs/CHANGELOG.pl.md`): Full technical and operational changelog shown on the Devlog timeline.
   - When releasing a new version, **always** update both What's New JSON files (EN + PL) and all three Changelog files in the same change set.
4. **Security (when relevant)** - root `SECURITY.md` plus in-app `Docs/SECURITY.en.md` and `Docs/SECURITY.pl.md` when security policy, reporting, data-trust boundaries, or supported-version notes change
5. **Architecture / data** - `Docs/ARCHITECTURE.md` and/or `Docs/DATA.md` when models, pipeline, storage, or service contracts change
6. **Testing** - `Docs/TESTING.md` when verification steps change
7. **i18n** - EN + PL strings in `src/LabelDesk/Localization/{en|pl}/*.json` (one JSON file per UI area: Print, Manage, Help, Settings, Error, Field, ...) - never hardcode operator strings in views/VMs
8. **Status / errors** - `ErrorKeys` for service failures; `UiStatus` / `LocalizeMessage` for operator status lines

### Hard rules

- Do **not** defer docs, changelog, security, or PL strings to "later" or another agent
- Do **not** update English-only guides/changelogs when PL counterparts exist
- Do **not** mix changes from different release versions in one changelog section
- Prefer short accurate notes over long essays
- In-app Help reads these markdown files from `Docs/` (copied to output) - stale docs ship to operators

### Done checklist (before claiming finished)

- [ ] Code + tests green for the change
- [ ] USER_GUIDE EN + PL (if operator-facing)
- [ ] CHANGELOG.md + CHANGELOG.en.md + CHANGELOG.pl.md (if user-visible)
- [ ] Changelog version/date section verified or created (same version/date in all three files)
- [ ] What's New JSON in `src/LabelDesk/HelpContent/{en|pl}/whats-new.json` updated (all versions maintained with user-focused highlights)
- [ ] App version metadata bumped to the same release version (`src/LabelDesk/LabelDesk.csproj` + `src/LabelDesk/AppVersion.cs`) when a new changelog release section is created
- [ ] SECURITY trio if security-facing
- [ ] Localization EN + PL keys for new UI copy
- [ ] ARCHITECTURE / DATA / TESTING if those surfaces moved
