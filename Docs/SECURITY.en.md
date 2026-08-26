# Security Policy

## Supported versions

Security fixes are applied on the latest release of LabelDesk.

## Reporting a vulnerability

Prefer a private GitHub security advisory on
[mateuszgadomski/LabelDesk](https://github.com/mateuszgadomski/LabelDesk).

Or email: **mateusz.gadomski.dev@gmail.com**

Do not file public issues for vulnerabilities that could expose local data or enable unauthorized printing on shared machines.

## Scope notes

LabelDesk stores data locally (JSON by default). Treat the data folder and printer queue as trusted-operator surfaces.

Keep the app and OS updated. Limit who can access the workstation and the LabelDesk data folder under `%LocalAppData%\LabelDesk`.
