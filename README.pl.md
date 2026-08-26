# LabelDesk

[English](README.md)

Aplikacja Windows do projektowania szablonów etykiet produktowych i druku (drukarki termiczne ZPL oraz biurowe przez sterownik Windows).

Definiujesz szablon raz (pola + układ). Codzienna praca: skan kodu → druk. Dane zostają na PC jako JSON w `%LocalAppData%\LabelDesk\Data` - bez chmury, bez telemetrii. Provider bazy jest zaplanowany za tymi samymi interfejsami repozytoriów.

| | |
|-|-|
| **Autor** | Mateusz Gadomski |
| **GitHub** | [github.com/mateuszgadomski](https://github.com/mateuszgadomski) |
| **Kontakt** | mateusz.gadomski.dev@gmail.com |
| **Licencja** | [MIT](LICENSE) - użycie prywatne i komercyjne; przy redystrybucji zachowaj copyright |
| **Stack** | C# / .NET 10 / WPF / MVVM + DI / xUnit |

---

## Pobieranie

Paczka Windows x64: [Releases](https://github.com/mateuszgadomski/LabelDesk/releases).

Rozpakuj folder i uruchom `LabelDesk.exe` (cały folder razem). Budowa ze źródeł niżej.

---

## Funkcje

Menu: **Drukowanie** (Drukuj, Historia) · **Zarządzanie** (Szablony, Etykiety) · **Aplikacja** (Ustawienia, Import, Pomoc). UI: polski / angielski. Wspólny chrome: tytuł u góry, status + akcje na dolnym pasku.

Screeny (**1600 × 900**) pod każdą sekcją poniżej.

Przewodnik operatora w tym samym zakresie: [USER_GUIDE.pl.md](Docs/USER_GUIDE.pl.md) · [EN](Docs/USER_GUIDE.en.md).

### Drukuj

Główne stanowisko skanu i druku.

- Pole kodu: skan (HID) albo wpisanie; placeholder widoczny do pierwszej litery; ramka z akcentem przy focusie
- Badge trybu z Ustawień: **Tryb: Skaner** albo **Tryb: Klawiatura**
- **Enter** albo **Drukuj etykietę** wysyła zlecenie
- Kopie: `-` / `+`, wpisana ilość, presety **1 / 5 / 10 / 25 / 50**, **Zapisz jako domyślną**; po udanym druku ilość wraca do 1
- Linia aktywnej drukarki, **Druk testowy** (obecność + kolejka), skrót do Ustawień
- **Kolejka i ostatnie wydruki**: W kolejce / W trakcie druku / Wydrukowano / Błąd, czas, ilość; w wierszu **Drukuj ponownie** i **Edytuj i drukuj**
- Link do pełnej **Historii**

**Tryb edycji (`E`) - nadpisania na zlecenie**

- Przełącznik na ekranie Drukuj; globalnie **Left Alt+E**, albo samo **E** przy włączonej kłódce HUD
- Otwiera **Edycja wydruku** tylko dla pól **Zmienna** (ważność, partia, waga itd. - to, co zdefiniujesz jako Zmienna)
- Pól **Dynamiczna** tu nie edytujesz; liczą się w momencie druku
- Opcjonalnie **Zapisz zmiany w etykiecie** wrzuca wartości do katalogu; bez tego zmiana dotyczy tylko tego zlecenia

**Tryb w tle / HUD (`B`)**

- **Tryb w tle** zwija okno do bezramkowego widgetu always-on-top; **Pełne okno** przywraca
- Globalne przechwytywanie skanera przy aktywnym HUD (cyfry nie lecą do innych aplikacji)
- Pokazuje stan Edit [E], liczbę kopii, status na żywo (gotowe / druk / wydrukowano / błąd)
- Kłódka na widgetcie: gołe `E` / `B` w systemie; bez kłódki Left Alt+E / Left Alt+B
- Przy włączonym Edit skan otwiera dialog nadpisań, potem wraca do HUD po druku

**Silniki druku** (auto z nazwy drukarki)

- **ZPL (Termiczny)** - ścieżka klasy Zebra; ten sam raster co podgląd/PDF, polskie znaki i odstępy 1:1
- **Sterownik Windows / Graficzny** - biurowe/atramentowe przez sterownik Windows (A4, A6 itd.)

![Druk](Docs/images/print.png)
![HUD](Docs/images/print-hud.png)

### Historia

- Jeden plik JSON na dzień; UI pokazuje czas **lokalny** (w pliku UTC)
- Kolumny: kiedy, kod, produkt, ilość, status, błąd (zlokalizowany)
- **Wyczyść historię** kasuje wszystkie pliki historii (dialog potwierdzenia)
- Usuwanie starszych niż N dni jest w **Ustawienia → Dane**, nie na tym ekranie

![Historia](Docs/images/history.png)

### Szablony

Szablon = schemat pól + wspólny układ dla wszystkich etykiet tego typu. Ekrany produktów nie są hardcodowane - wynikają z szablonu.

**Przegląd**

- Lista szablonów + duży podgląd układu na żywo
- **Dodaj szablon**, **Edytuj**, **Sklonuj**, **Usuń**
- Usunięcie szablonu może skasować też wszystkie powiązane etykiety (licznik w czerwonym ostrzeżeniu)

![Szablony](Docs/images/templates.png)

**Role pól**

| Rola | Co robi |
|------|---------|
| **Etykieta** | Wartość na produkcie; edycja w Etykietach |
| **Stała** | Wartość na szablonie; ta sama dla każdego produktu typu |
| **Zmienna** | Pytana w trybie edycji druku (`E`) |
| **Dynamiczna** | Reguła liczona przy druku; **Ustaw** otwiera edytor reguły |

Pól systemowych **barcode** i **name** nie usuniesz. **Id** szablonu to string liczbowy (`1`, `2`, …).

**Reguły dynamiczne**

- Losowy tekst z listy
- Data bieżąca (format, np. `dd.MM.yyyy`)
- Data z offsetem (+/- dni / miesiące / lata)
- Losowa data w zakresie
- Własny wzorzec z tokenami: `{today:format}`, `{date:+30d:format}`, `{random:A|B}`, `{rand_num:100..999}`
- Podgląd na żywo + przerzucenie w dialogu reguły

**Rich text** na Etykiecie / Stałej / Zmiennej: pogrubienie `**` / kursywa `*` / podkreślenie `__` / nowe linie w edytorze formatowania. Markdown w podglądzie i PDF; na termice bez surowych znaczników.

Prawy panel wskazówek przy polach tłumaczy każdą rolę w trakcie edycji.

![Pola szablonu](Docs/images/template-fields.png)

**Kreator nowego szablonu (3 kroki)**

1. **Pola** - nazwa, pola, stałe, dynamiczne  
2. **Wzorcowa etykieta** - pierwszy produkt pod podgląd (albo pomiń)  
3. **Układ** - projekt z podglądem zasilanym ze wzorca  

Badge'e **Krok 1 / 2 / 3** i panele tipów prowadzą przez flow.

**Edytor układu** (z Edytuj - bez osobnej pozycji w menu)

- Drzewo struktury: Układ → wiersze (1-4 kolumny) → pola; dodawanie / przesuwanie / usuwanie
- Pusty układ: akcent na panelu Układ + MiniTip; główne **Dodaj wiersz** w przyklejonych akcjach na dole
- Po dodaniu wierszy: MiniTipy click-to-edit na strukturze i podglądzie
- Karta prowadzenia **Krok 1 → 2 → 3**: wybierz poziom → geometria → sprawdź podgląd i zapisz
- Inspectory Układ / Wiersz / Pole w tej samej kolejności kontroli (najpierw marginesy, potem geometria, treść, akcje)
- Marginesy per strona; szerokość w % etykiety; wysokość w mm; odstępy ułamkowe (`0.5` / `0,5`)
- Auto wysokość (bez pustych „duchów”); opcjonalne kreski wierszy (grubość, szerokość)
- Układ kolumn: Fill / Start / Center / End / Równo między / wokół / wszędzie
- Treść w pionie na etykiecie: Góra / Środek / Dół / Równo między / wokół / wszędzie (to samo w podglądzie, druku, PDF)
- Tekst: czcionka Windows, rozmiar (pt), B/I/U, wyrównanie H/V
- Opcjonalny **Pokaż prefiks** z własną czcionką/stylem, opcjonalnym `:`, prefiks w osobnej linii
- Element kodu: opcjonalne cyfry HRI pod paskami
- Dane podglądu: próbka albo wybór realnej etykiety (filtr, sort Nazwa/Kod, stronicowanie, Enter/Esc)
- Rozmiar etykiety (mm + DPI) pod podglądem → **Zmień rozmiar w Ustawieniach**
- Dolny pasek: **Wstecz**, **Edytuj pola w szablonie**, **Pobierz PDF**, **Zapisz układ** (przygaszony dopóki czysto; hint o niezapisanych)

![Edytor layoutu](Docs/images/layout-editor.png)

### Etykiety

Katalog produktów dla wszystkich szablonów.

- Filtr z lewej: **Wszystkie szablony** albo jeden (z licznikami)
- Szukaj: Id, kod, nazwa, nazwa szablonu
- Siatka: Id, Kod kreskowy, Nazwa, Szablon
- Pasek: **Drukuj** (1 kopia), **Pobierz PDF** (skala 1:1 wg Ustawień), **Dodaj**, **Import**, **Edytuj**, **Sklonuj**, **Usuń**
- Dodaj/Edytuj: wybór szablonu (pola odświeżają się pod typ), kod, nazwa, edytory z formatowaniem

![Etykiety](Docs/images/labels.png)

### Import

Import hurtowy pod realne, często bałaganiarskie pliki (CSV / XLSX / XLSM / XLS), nie tylko czyste tabele.

**Krok 1 - Szablon i plik**

- Wybór szablonu docelowego i pliku
- Wykrywanie kodowania / separatora / liczby wierszy
- Dialog **przykładów reguł** (skład HTML, obcięcie prefiksu nazwy, stała wartość dla wszystkich, EAN z pliku, tekst między znacznikami)

**Krok 2 - Mapowanie i Smart Text Extractor**

Na każde pole szablonu:

| Reguła | Po co |
|--------|--------|
| Cała wartość z pliku | Przycięta komórka jak jest |
| Stała wartość dla wszystkich | Ta sama wartość w każdym wierszu (np. `50g`) bez kolumny |
| Tekst po frazie | Wszystko po znaczniku (np. po `Składniki:`) |
| Tekst między znacznikami | Między startem a końcem |
| Usuń prefiks | Obcięcie wiodącej frazy z nazw |
| Limit słów | Pierwsze N słów (opcjonalnie z pominięciem) |
| Regex | Wzorzec z grupą `(?<val>...)` |
| Fallback | Gdy komórka pusta |

Dodatkowo:

- Auto-dopasowanie typowych nazw kolumn (EAN, Name, Composition, …)
- **Stałe** szablonu jako wartości stałe (bez mapowania z pliku)
- Czyszczenie HTML / dekodowanie encji przy bogatych komórkach
- Polityka duplikatów: **Aktualizuj** / **Pomiń** / **Przerwij** przy duplikacie
- Podgląd na żywo pierwszych 5 wierszy (kod, nazwa, pola własne, Valid/Błąd)
- **Podgląd pól** - pełny wyekstrahowany obiekt dla wiersza preview

**Krok 3 - Start i raport**

- Postęp z licznikami wierszy; **Anuluj import**
- Podsumowanie: Nowe / Zaktualizowane / Pominięte / Błędy
- Log wiersz po wierszu; **Eksportuj raport…**; **Importuj kolejny plik** albo **Przejdź do listy etykiet**

![Import krok 1](Docs/images/import-first-step.png)
![Import mapowanie](Docs/images/import-mapping.png)
![Import raport](Docs/images/import-report.png)

### Ustawienia

Zakładki po lewej; **O aplikacji** zawsze po prawej.

| Zakładka | Zawartość |
|---------|-----------|
| **Drukarka i etykieta** | Lista drukarek; karta silnik / status / aktywny rozmiar; presety lub własny W×H mm; DPI; dodaj/usuń własne rozmiary; **Druk testowy** |
| **Wygląd** | Motyw **Auto / Jasny / Ciemny**; godziny jasnego motywu (Auto); język EN/PL (podgląd layoutu podąża za motywem) |
| **Wejście** | Wejście kodu Skaner (HID) vs Klawiatura; domyślna liczba kopii |
| **Dane** | Retencja historii (dni); wybór magazynu: **Pliki lokalne** (aktywne) oraz **Baza danych (wkrótce)** widoczna, ale wyłączona - provider DB to plan na później za tymi samymi interfejsami repozytoriów; ścieżka folderu; **Usuń starsze niż retencja** |

**O aplikacji:** wersja, autor, kontakt, GitHub, MIT; **Co nowego** / **Pokaż licencję** / **Polityka bezpieczeństwa** otwierają Pomoc.

Stopka: **Zapisz ustawienia** na każdej zakładce.

![Ustawienia](Docs/images/settings.png)

### Pomoc

| Zakładka | Zawartość |
|----------|-----------|
| **Przewodnik** | Master-detail: tematy z wyszukiwaniem + kroki, skróty, tipy |
| **Co nowego** | Highlights wydania dla operatora |
| **Devlog** | Pełny changelog techniczny |
| **Bezpieczeństwo** | Dane lokalne / zgłaszanie luk |
| **Licencja** | MIT |

Tematy przewodnika: druk, HUD, etykiety, szablony, role pól, projektant układu, import, historia, ustawienia.

![Pomoc](Docs/images/help.png)

### System wskazówek (w całej aplikacji)

To nie osobna pozycja menu - jest wbudowane w ekrany:

- **TipGuidePanel** - karty tipów z badge'ami **Krok 1 / 2 / 3** (kreator szablonu, struktura layoutu, import itd.)
- **MiniTip** - krótkie hinty inline (drzewo struktury, pusty układ, click-to-edit na podglądzie)
- Opisy ról na szynie pól szablonu
- Wspólna linia statusu na dole (sukces/błąd, auto-hide); potwierdzenia przy usuwaniu / klonowaniu / czyszczeniu / retencji

---

## Wymagania

- Windows 10/11 x64
- Zip z Releases: self-contained (bez osobnego .NET)
- Ze źródeł: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

---

## Budowa ze źródeł

```bash
dotnet restore LabelDesk.slnx
dotnet build LabelDesk.slnx -c Release
dotnet test LabelDesk.slnx -c Release
dotnet run --project src/LabelDesk
```

Publish self-contained (jak asset w Release):

```bash
dotnet publish src/LabelDesk/LabelDesk.csproj -c Release -r win-x64 --self-contained true -o artifacts/LabelDesk-win-x64
```

Uruchom `artifacts/LabelDesk-win-x64/LabelDesk.exe`.

---

## Układ projektu

```
src/LabelDesk/          Aplikacja WPF (MVVM + DI)
  Models/               Produkty, szablony, layout, Result
  Services/             Repozytoria, pipeline druku, ekstraktory importu, i18n, pomoc
  Printing/             RAW/ZPL i ścieżka Windows
  ViewModels/           VM stron (większe rozbite na partiale)
  Views/ Themes/        UI + wspólne tokeny designu
  Controls/             TipGuidePanel, MiniTip, edytory pól
  Localization/         Stringi EN/PL per obszar UI
  HelpContent/          Co nowego + tematy przewodnika (JSON)
tests/LabelDesk.Tests/  xUnit + FluentAssertions
Docs/                   Przewodniki, architektura, dane, testy, changelog
```

CI (GitHub Actions): restore / build / test na `windows-latest` z .NET 10.

Oczekiwane błędy idą przez `Result` (bez crashowania ścieżek operatora). Storage za interfejsami (`IProductRepository`, …) - przyszły DB provider bez przepisywania UI.

---

## Testy

Automaty na krytycznym rdzeniu:

- helpery / geometria kodu kreskowego
- kodowanie grafiki ZPL (`^GFA`) i pipeline renderu
- JSON repozytorium produktów
- parsery importu i ekstraktory tekstu
- czyszczenie historii (retencja)
- ładowanie treści Pomocy
- smoke testy wybranych ViewModeli

Chrome UI i pełny E2E do spoolera głównie manualnie - [Docs/TESTING.md](Docs/TESTING.md).

```bash
dotnet test LabelDesk.slnx
```

---

## Dokumentacja

| Plik | Cel |
|------|-----|
| [USER_GUIDE.pl.md](Docs/USER_GUIDE.pl.md) / [en](Docs/USER_GUIDE.en.md) | Operatorzy |
| [ARCHITECTURE.md](Docs/ARCHITECTURE.md) | Kształt aplikacji |
| [DATA.md](Docs/DATA.md) | Układ na dysku |
| [TESTING.md](Docs/TESTING.md) | Auto + manual |
| [CHANGELOG.pl.md](Docs/CHANGELOG.pl.md) | Devlog |
| [SECURITY.md](SECURITY.md) | Zgłaszanie luk |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Oczekiwania wobec PR |

Pomoc w aplikacji czyta te same markdowny z `Docs/` (kopiowane do outputu).

---

## Licencja

MIT - zobacz [LICENSE](LICENSE).

Copyright (c) 2026 Mateusz Gadomski.

Przy redystrybucji (źródła lub binarki) zostaw copyright i tekst MIT. Ustawienia → O aplikacji pokazuje autora, email i to repozytorium.
