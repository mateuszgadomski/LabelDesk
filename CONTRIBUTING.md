# Contributing to LabelDesk

## Development

- Install [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Recommended editor: Cursor or VS Code with **DotRush** (Microsoft C# Dev Kit is not available in Cursor)

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/LabelDesk
```

## Pull requests

- Keep docs living with the code (same PR): user guides EN/PL, changelog EN/PL trio, security docs when relevant, architecture/data/testing when those surfaces change. See `.cursor/rules/labeldesk.mdc`
- Add or update unit tests for barcode, ZPL rendering, and JSON repositories
- UI strings: update both English and Polish files under `src/LabelDesk/Localization/{en|pl}/`
- Do not commit secrets, real customer data, or machine-specific paths

## Code style

- Follow `.editorconfig`
- Prefer `Result` / typed outcomes for expected failures
- No noisy comments; name things clearly instead
