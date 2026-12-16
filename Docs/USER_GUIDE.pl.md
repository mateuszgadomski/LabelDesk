# LabelDesk - instrukcja

LabelDesk drukuje etykiety produktow na drukarkach zgodnych z ZPL, korzystajac z lokalnych plikow JSON.

## Szybki start

1. Otworz **Ustawienia** i wybierz drukarke. Aplikacja automatycznie dopasuje silnik wydruku (ZPL dla etykieciarek termicznych lub Sterownik Windows / Graficzny dla standardowych drukarek biurowych, takich jak Epson, HP, Canon na dowolny format A4/A6). Wydruk termiczny uzywa tego samego obrazu co podglad i PDF, wiec polskie znaki i odstepy sa 1:1 na etykiecie.
2. Sprawdz rozmiar etykiety (domyslnie 100x100 mm @ 203 DPI). Presety obejmuja popularne formaty sklepowe, m.in. 40x30, 58x60, 100x150 mm, oraz Wlasny.
3. Wybierz **Wprowadzanie kodu**: Skaner (HID) albo Klawiatura.
4. Przejdz do **Drukuj** (sekcja Drukowanie), zeskanuj lub wpisz kod, potem Enter albo **Drukuj**.
5. Przykladowy produkt: `5901234567893` (Earl Grey / Tea).

## Drukowanie

- Główny pulpit drukowania jest elegancko wycentrowany, zapewniając czytelną przestrzeń roboczą dla operatora.
- Pole kodu kreskowego wyswietla placeholder ("Zeskanuj kod kreskowy etykiety" / "Wpisz kod kreskowy etykiety") zawsze, gdy nie wpisano zadnego tekstu - bez ukrywania go po kliknieciu. Ramka pola podswietla sie akcentem gdy aktywna.
- Tryb wejscia wyswietlany jest jako czysty tekst "Tryb: Skaner" lub "Tryb: Klawiatura" obok tytulu (bez ramkowanego badge).
- **Enter** zatwierdza pole kodu i wysyła zadanie do drukarki.
- Po prawej stronie pola kodu kreskowego znajduje się zintegrowany przełącznik **[E] Tryb edycji**. Kliknięcie (lub wciśnięcie **E** na klawiaturze) włącza podświetlony na niebiesko tryb edycji zmiennych przed drukiem (otwiera okno z polami takimi jak data, partia, gramatura).
- Poniżej znajduje się wygodny pasek liczby kopii: stepper `[-]` `[+]`, bezpośrednie pole, szybkie presety (1, 5, 10, 25, 50) oraz opcja zapisu domyślnej liczby kopii. Po udanym wydruku ilość wraca do 1.
- Na dole panelu widoczna jest aktualnie wybrana drukarka wraz z przyciskiem **Druk testowy** (wykonuje szybki test z pełną weryfikacją obecności i stanu kolejki) oraz bezpośrednim odnośnikiem do **Ustawień**.
- **Tryb w tle (Kompaktowy HUD - Klawisz B)**:
  - Wciśnięcie klawisza **B** (lub kliknięcie przycisku **Tryb w tle (B)** w nagłówku) przekształca aplikację w przezroczysty, bezramkowy pływający widget (Always on Top) w rogu ekranu bez systemowych obramowań Windows, dzięki czemu nie zasłania oglądanego filmu czy pulpitu.
  - **Globalny skaner w tle**: fizyczny skaner kodów kreskowych (wedge) jest automatycznie wyłapywany w tle i drukuje etykiety natychmiast, bez wpisywania cyfr w aktywne okno przeglądarki czy filmu.
  - **Skróty globalne i kłódka (Lock)**:
    - `Ctrl+E` przełącza tryb edycji, a `Ctrl+B` przywraca pełne okno z dowolnego miejsca w systemie.
    - Przycisk kłódki `[ 🔒 Lock ]` na widgetcie pozwala na używanie pojedynczych liter `E` i `B` bez wciskana klawisza Ctrl.
  - Widget można swobodnie chwycić myszą i przeciągnąć w dowolne miejsce ekranu.
  - Wyświetla aktualny stan **Trybu edycji [E]**, nakład, przycisk przywrócenia pełnego okna (**B**) oraz czytelny pasek logu ostatniego wydruku na żywo (zielony znacznik dla sukcesu z nazwą i kodem EAN, czerwony w przypadku błędu).
  - W trybie edycji (`E`), po zeskanowaniu kodu kreskowego aplikacja automatycznie otwiera formularz edycji zmiennych, a po zatwierdzeniu druku wraca do pływającego widgetu.
- **Kolejka i ostatnie wydruki**: Na bieżąco prezentuje ostatnie zadania drukowania wraz ze statusami (**W trakcie druku**, **Wydrukowano**, **Błąd**, **W kolejce**), dokładną godziną i liczbą sztuk. Przy każdym zadaniu dostępne są akcje: **Drukuj ponownie** (natychmiastowy ponowny wydruk 1-kliknięciem z zachowaniem parametrów) oraz **Edytuj i drukuj** (otwiera okno edycji zmiennych z wartościami z tego zadania).

## Etykiety

W nawigacji: **Zarządzanie** -> **Etykiety**. Lewy panel: **Wszystkie typy** oraz każdy typ (z licznikiem). Wybór typu filtruje listę.
Tabela prezentuje kolumny: **Id** (1, 2, 3...), **Kod kreskowy**, **Nazwę** oraz **Szablon**.
Wyszukiwarka pozwala na natychmiastowe filtrowanie po numerze **Id**, kodzie kreskowym, nazwie oraz nazwie szablonu.

Pasek akcji u góry tabeli jest podzielony na logiczne grupy:

- **Drukuj**: Natychmiast wysyła zaznaczoną etykietę do aktywnej drukarki (1 szt.).
- **Pobierz PDF**: Generuje i zapisuje etykietę w postaci pliku PDF w skali 1:1 według skonfigurowanych wymiarów.
- **Dodaj**: Otwiera okno tworzenia nowego produktu. Umożliwia swobodny wybór szablonu (typu produktu) z listy rozwijanej - po zmianie szablonu pola formularza dynamicznie dostosowują się do wybranego typu.
- **Importuj**: Przenosi bezpośrednio do kreatora masowego importu etykiet z plików zewnętrznych.
- **Sklonuj**: Tworzy kopię zaznaczonej etykiety z nowym kodem kreskowym, dopiskiem `(kopia)` w nazwie oraz skopiowanymi wartościami wszystkich pól.
- **Edytuj** i **Usuń**: Edycja wartości pól lub usunięcie wybranego produktu z bazy.

## Import etykiet (CSV, XLSX, XLSM)

W nawigacji: **Aplikacja** -> **Import** (lub przycisk **Importuj** w Etykietach).

Trzyetapowy inteligentny kreator masowego importu produktów:

1. **Wybór szablonu i pliku**:
   - Wskaż szablon docelowy (np. Herbata, Kawa) oraz plik z danymi (`.csv`, `.xlsx`, `.xlsm`, `.xls`).
   - Program automatycznie wykrywa kodowanie, separator kolumn oraz liczbę wierszy z danymi.
   - Kodowanie CSV: UTF-8 (z BOM lub bez), UTF-16 z BOM oraz Windows-1250 (Excel "CSV" w polskim Windows) są czytane poprawnie, więc polskie litery zostają nienaruszone.
2. **Mapowanie kolumn i inteligentne reguły ekstrakcji (Smart Text Extractor)**:
   - Dopasuj kolumny pliku do pól szablonu (automatyczne dopasowanie dla standardowych nazw takich jak EAN, Nazwa, Skład).
   - Zdefiniuj reguły transformacji tekstu:
     - **Cała wartość z pliku**: pobiera pełną wartość komórki.
     - **Wartość ręczna dla wszystkich**: pozwala wpisać ręcznie jedną stałą wartość (np. `50g` lub `Polska`), która zostanie przypisana do każdej importowanej etykiety bez konieczności posiadania kolumny w pliku.
     - **Po tekście**: wyciąga tekst występujący po zadanym słowie kluczowym (np. po frazie `Skład:`).
     - **Tekst pomiędzy**: wyciąga fragment tekstu pomiędzy dwoma znacznikami (np. od `Skład:` do `Kraj:`).
     - **Wytnij początek / prefiks**: usuwa zbędny prefiks z nazwy produktu (np. `Herbata Czarna `).
     - **Ogranicz do liczby słów**: pobiera zadaną liczbę słów po frazie.
     - **Wzorzec Regex**: dla zaawansowanych użytkowników z grupą dopasowania `(?<val>...)`.
     - **Wartość domyślna (gdy puste)**: wartość wstawiana automatycznie, gdy w pliku komórka jest pusta.
   - **Podgląd na żywo (Live Preview)**: natychmiastowy podgląd wyników działania reguł na pierwszych 5 wierszach pliku z walidacją poprawności kodu i nazwy oraz przyciskiem **Podgląd pól** otwierającym pełne zestawienie wszystkich wyekstrahowanych wartości dla wybranej etykiety.
   - **Obsługa duplikatów**: wybór strategii dla istniejących kodów kreskowych (Zaktualizuj istniejące / Pomiń istniejące / Zgłoś błąd).
3. **Wykonanie importu i raport**:
   - Pasek postępu z licznikiem wierszy i możliwością anulowania.
   - Raport końcowy (Dodano nowych, Zaktualizowano, Pominięto, Błędy) oraz szczegółowy dziennik operacji z możliwością eksportu do pliku tekstowego.

## Szablony etykiet (pola i uklad)

W nawigacji: **Zarzadzanie** -> **Szablony**.

**Szablony etykiet** - lista wpisow i duzy podglad ukladu. Glowna akcja to **Edytuj**. **Dodaj** / **Sklonuj** / **Usun** zarzadzaja wpisami. Usunięcie szablonu usuwa bezpowrotnie powiązany szablon oraz wszystkie należące do niego produkty i etykiety, co jest wyraźnie wyszczególnione na czerwono w oknie potwierdzenia wraz z liczbą usuwanych produktów.

Chrome strony (jak w calej aplikacji): tytul + opis u gory; **Wstecz**, status i glowne akcje na **dolnym pasku**.
Potwierdzenia i bledy sa pokazywane na tej dolnej linii statusu obok akcji (nie wewnatrz paneli strony).
Komunikaty statusu znikaja automatycznie po krotkim czasie: sukces ok. 4 sekundy, blad ok. 9 sekund.

- **Edytuj pola** - z Edytora etykiety przez **Edytuj pola w szablonie** (albo **Wroc do edycji pol** przy tworzeniu szablonu) obok **Pobierz PDF** na dolnym pasku. Przejście do edycji pól automatycznie zapisuje robocze zmiany układu, chroniąc przed ich utratą. Nazwa szablonu, identyfikator, wskazówka o polach systemowych oraz przycisk **Dodaj pole** są stale przypięte na górze widoku, a cała pozostała wysokość kolumny przeznaczona jest na przewijanie listy pól. Oznaczenie **Pole systemowe** umieszczone jest w dedykowanej linii pod kluczem, co zapewnia idealne wyrównanie kolumn i jednakową wysokość nagłówków. W prawym panelu bocznym umieszczono pionowy przewodnik ról pól: **Etykieta** (wartość edytowana w liście produktów), **Stała** (stała wartość dla szablonu), **Zmienna** (wartość zmieniana przy szybkim druku) oraz **Dynamiczna** (wartość generowana automatycznie w momencie wydruku według reguły). Pola dynamiczne nie pojawiają się w oknie szybkiej edycji przed drukiem. Kliknięcie przycisku **Reguła...** otwiera dedykowany edytor reguły z podglądem na żywo i przyciskiem testowego losowania:
  - **Losowy tekst z listy** - losuje jedno ze zdań lub haseł zdefiniowanych w liście (np. życzenia, sentencje).
  - **Bieżąca data** - wstawia datę z dnia wydruku w wybranym formacie (np. `dd.MM.yyyy`, `yyyy-MM-dd`).
  - **Data z przesunięciem** - automatycznie wylicza datę w przód/tył o zadaną liczbę dni, miesięcy lub lat (np. dzisiaj + 30 dni, + 6 miesięcy).
  - **Losowa data w przedziale** - losuje datę w zadanym zakresie miesięcy od bieżącej daty i dni miesiąca.
  - **Własny wzorzec z tokenami** - pozwala łączyć dowolny tekst z tokenami dynamicznymi (`{today:format}`, `{date:+30d:format}`, `{random:A|B}`, `{rand_num:100..999}`).
    Wartości stałe, pola produktów oraz zmienne wydruku posiadają mini edytor tekstu z przyciskami szybkiego formatowania (Pogrubienie `**`, Kursywa `*`, Podkreślenie `__`, Nowa linia `↵`) i obsługą wielu linii. `barcode` i `name` nie da sie usunac. **Id** to numer (`1`, `2`, …), nie slug z nazwy. Dolny pasek: **Wstecz** oraz **Kontynuuj** (zapisuje pola i przechodzi do edycji ukladu).
- **Dodaj typ** - kreator w 3 krokach:
  1. **Krok 1: Pola** - konfiguracja nazwy szablonu, pól i stałych.
  2. **Krok 2: Wzorcowy produkt** - utworzenie pierwszego produktu dla szablonu z automatycznym przypisaniem do podglądu na żywo (można też pominąć ten krok).
  3. **Krok 3: Układ** - projektowanie układu etykiety na żywo z danymi nowo utworzonego produktu.
- Onboarding nowego szablonu: Krok 1 z 3 (Pola), Krok 2 z 3 (Wzorcowy produkt), Krok 3 z 3 (Układ) z podglądem na żywo danych produktu. Dane podglądu są także automatycznie domyślne przy edycji szablonu.
- **Edytuj uklad** - drzewo **Struktura**: karta Uklad obejmuje karty wierszy; wiersze obejmuja pola. Tytuly sa wycentrowane, a nowo dodawane elementy i wiersze domyslnie tworzone sa jako wycentrowane w poziomie i w pionie (z domyslnie wylaczonym przedrostkiem etykiety). Krotki MiniTip pod Struktura po pojawieniu sie wierszy: kliknij wiersz lub pole, by edytowac. Gdy uklad jest pusty, prawy panel **Uklad** ma niebieski tytul i MiniTip, a primary **Dodaj wiersz** jest w stalym dolnym panelu akcji (tam gdzie przesun/usun wiersz/pole). W **Pole** klucz pola jest pierwsza kontrolka. Podglad tez uzywa MiniTip (kliknij pole / setup wiersza oraz informacja, ze edytowany jest domyslny uklad szablonu dla wszystkich jego etykiet). Pod podgladem: biezacy rozmiar etykiety (mm + DPI), potem **Zmien rozmiar etykiety w ustawieniach** (link otwiera Drukarka i etykieta). Marginesy ukladu osobno: gora/dol/lewo/prawo; przerywana granica tresci poza polami. **Wyrównanie w pionie** (Góra / Środek / Dół / Równo między / Wokół / Równo wszędzie) pozwala zbalansować rozłożenie wierszy w pasie treści automatycznie – to samo na podglądzie, druku i PDF. Wiersz: 1-4 kolumny; osobne **Marginesy wiersza (%)** (2x2: gora/dol/lewo/prawo) wyliczane jako % calego obszaru roboczego etykiety (dzieki czemu marginesy sa jednakowe i spojne pomiedzy wierszami roznych wysokosci), opcja **Automatyczna wysokosc (Auto)** z precyzyjnym dopasowaniem do realnej liczby linii tekstu bez sztucznych pustych wierszy, **Szerokosc (%)** (domyslnie 100), **Wyrownanie wiersza** (Lewo/Srodek/Prawo), **Ulozenie kolumn** (Wypelnij / Od lewej / Do srodka / Od prawej / Rowno miedzy / Wokol / Rowno wszedzie) oraz **Kreski rozdzielajace** (opcjonalna kreska nad wierszem i pod wierszem z delikatna gruboscia 0.5 pt, wysrodkowana czesciowa szerokoscia 80% oraz pelna regulacja szerokosci i grubosci). Pole: **Szerokosc (% wiersza)** (0 = auto; przy kilku polach bez nakladania). Przy polu tekstowym: czcionka systemowa Windows (Arial, Calibri, … - podglad pokazuje prawdziwa twarz; drukarka uzywa skalowalnego ZPL), rozmiar (pt) z hintem max, pogrubienie / kursywa / podkreslenie, a takze **Poziomo** (Lewo/Srodek/Prawo) i **Pionowo** (Gora/Srodek/Dol) bezposrednio w bloku formatowania tekstu; **Wyswietlaj przedrostek** (domyslnie wylaczony) ma opcjonalny dwukropek `:`, przedrostek w nowej linii i w pelni niezalezny styl przedrostka (wlasny rozmiar czcionki, pogrubienie, kursywa, podkreslenie). Formatowanie Markdown w tresci pol (`**pogrubienie**`, `*kursywa*`, `__podkreslenie__`) jest poprawnie renderowane jako rzeczywiste style zarowno na podgladzie, jak i w plikach PDF oraz na wydrukach ZPL bez drukowania surowych gwiazdek. Skala i odstepy podgladu odpowiadaja 1:1 eksportowi PDF. Prawa sekcja **Edycja**: przy Ukladzie **Dodaj wiersz**; przy wierszu: szerokosc/wyrownanie/ulozenie kolumn, kreski rozdzielajace, przesun/usun i liczba kolumn; przy polu: przesun/usun i wlasciwosci. Dolny pasek: **Pobierz PDF** (strona 1:1 w rozmiarze z Ustawien/DPI, otwiera po zapisie), **Zapisz uklad** wygaszony bez zmian; przy dirty tip **Niezapisane zmiany** obok, a komunikaty sukcesu/bledu w spolnej dolnej linii statusu. **Wstecz** odrzuca dirty.
- Osobna notka pomocnicza pod opcja kursywy zostala usunieta z edycji pola, zeby panel byl czystszy.
- Pola marginesow w sekcji Uklad i Pole maja teraz kompaktowy uklad 2x2 (Gora/Dol/Lewo/Prawo), co ulatwia szybsza edycje.
- Sekcje inspektora Uklad/Wiersz/Pole maja teraz spojna kolejnosc kart i rozmieszczenie pol, dzieki czemu podobne ustawienia sa zawsze w przewidywalnych miejscach.
- Pole Szerokosc (% wiersza) nie pokazuje juz dodatkowego hinta; opcja Wyswietlaj przedrostek nie dubluje przedrostka, gdy wartosc juz zaczyna sie od etykiety pola.
- W inspektorze pola Klucz pola dziala tylko jako selector, przelaczniki stylu sa kompaktowymi ikonkami B/I/U z tooltipami, a opcja Wyswietlaj przedrostek jest w osobnej linii.
- Dodatkowe srodnaglowki inspektora (Margines elementu / Rozmiar i wyrownanie / Edycja) zostaly usuniete, aby utrzymac spojna hierarchie sekcji.
- Pod podgladem mozna wybrac zrodlo danych podgladu z popupa: domyslne wartosci probkowe albo realny produkt z wybranego typu. Filtrowanie jest w samym popupie, nad kontrolkami wyboru. Picker ma sortowanie (Nazwa/Kod), stronicowanie dla dlugich list, Enter do zatwierdzenia i Esc do zamkniecia. Te same dane sa uzywane przy **Pobierz PDF**.
- Filtrowanie danych podgladu jest teraz w popupie, wiec wpisywanie filtruje od razu bez zmniejszania podgladu etykiety.
- Pole wyszukiwania ma teraz placeholder wewnatrz inputa, a w wierszu sortowania jest licznik wynikow aktualizowany na zywo podczas filtrowania.
- Akcja potwierdzenia wyboru w pickerze ma teraz etykiete **Akceptuj wybor**, z jasniejsza intencja po wskazaniu pozycji.
- Blok danych podgladu jest wizualnie oddzielony od podpowiedzi o rozmiarze etykiety, co ulatwia skanowanie ekranu.
- Akcje edycji wiersza/pola sa teraz w stalej dolnej karcie akcji poza scrollem inspektora.
- Gdy picker zrodla podgladu jest otwarty, popup pozostaje poza kolumna podgladu, wiec etykieta zachowuje pelna wysokosc.
- W Edytorze ukladu zaznaczenie wiersza lub pola w Strukturze/podgladzie nie zmienia juz rozmiaru kart ani slotow; hover i selekcja maja subtelne, wyrownane przejscia (timing/easing), zeby feedback byl stabilny i wizualnie rowny.
- W Edytorze ukladu sekcja Struktura ma teraz osobna karte krokow z badge **Krok 1/2/3** (wybierz poziom -> ustaw geometrie -> sprawdz podglad i zapisz).
- W ciemnym motywie dopracowano kontrast hover dla celow selekcji w Strukturze/podgladzie, zeby czytelnosc stanu aktywnego byla porownywalna z jasnym motywem.
- Opcja Wyswietlaj przedrostek lepiej wykrywa duplikaty dla typowych form (np. `Etykieta: wartosc`, `Etykieta： wartosc`, `Etykieta - wartosc` oraz wartosc rowna samej etykiecie).
- W formatowaniu pola tekstowego przedrostek moze byc pokazany w osobnej linii, moze opcjonalnie miec dwukropek `:`, i moze miec osobny styl (czcionka, rozmiar, pogrubienie, kursywa, podkreslenie) niezalezny od wartosci. Przelaczniki B/I/U w ukladzie (tekst i przedrostek) trafiaja na wydruk tak samo jak formatowanie markdown w wartosciach pol, takze dla czcionek bez osobnego kroju Bold.
- Gdy wlaczone jest **Pokaz tekst kodu**, cyfry pod paskami sa wystarczajaco duze do odczytu na etykiecie termicznej (tak samo na podgladzie i w PDF).
- **Odstep wierszy** / **Odstep kolumn** (oraz odstep w wierszu) przyjmuja wartosci po przecinku, np. `0,5` lub `1.5`.
- **Wyswietlaj przedrostek** jest pod standardowymi ustawieniami tekstu, a zaawansowane opcje przedrostka sa pokazane w osobnym bloku z ramka dla lepszej czytelnosci.

## Historia

Jeden plik JSON na dzien. Czasy w interfejsie sa lokalne (w pliku nadal UTC).
Przycisk **Wyczysc historie** usuwa cala historie. W Ustawieniach mozesz usunac tylko pliki starsze niz retencja.
Bledy sa pokazywane w biezacym jezyku UI.

## Ustawienia i motywy

Ustawienia w 2 kolumnach. Zakladki po lewej: **Drukarka i etykieta**, Wyglad, Wejscie, Dane. Po prawej: **O aplikacji** (wersja, autor Mateusz Gadomski, email kontaktowy, repo GitHub, Co nowego / Licencja / Bezpieczenstwo), wycentrowane w kolumnie. Wspolne odstepy strony daja wiecej powietrza nad akcjami stopki (**Zapisz ustawienia**, **Druk testowy** itd.).
Karta prowadzenia krokowego w Ustawieniach zostala usunieta, wiec prawa kolumna pokazuje tylko **O aplikacji** i zwiazane linki.
Zakladki w Ustawieniach i Pomocy maja bardziej plaski, bezramkowy wyglad; zaznaczone zakladki korzystaja z dedykowanych kolorow motywu (tlo/tekst/podkreslenie), z lepszym kontrastem w jasnym i ciemnym trybie.
Karty krokow maja wspolny uklad wierszy i stala szerokosc badge, dzieki czemu prowadzenie jest rowno wyjustowane w Szablonach, Edytorze etykiety i Ustawieniach.
Motyw Auto/Jasny/Ciemny na wspolnych tokenach (Accent dla zaznaczen). Podglad ukladu podaza za motywem.
**Wprowadzanie kodu** - Skaner vs Klawiatura.

## Pomoc

Moduł **Pomoc** został zbudowany w przejrzystym, nowoczesnym układzie typu Master-Detail (wzorowanym na kreatorze instrukcji importu):

- **Przewodnik użytkownika**: Lewa kolumna zawiera skategoryzowaną listę 9 kluczowych zagadnień z natychmiastowym polem wyszukiwania. Prawa kolumna prezentuje uporządkowaną kartę z opisem funkcjonalności, krokami operacyjnymi krok po kroku, tabelą kluczowych skrótów klawiszowych oraz praktycznymi wskazówkami dla operatora.
- **Co nowego**: Zwięzłe, zorientowane na korzyści podsumowanie nowości dla każdego wydania, napisane przyjaznym językiem użytkownika końcowego wraz z instrukcją jak używać nowych funkcji w codziennej pracy.
- **Devlog**: Pełny, chronologiczny rejestr techniczny zmian (oś czasu wydań, szczegóły refaktoryzacji, API, architektury i poprawek).
- **Bezpieczeństwo i Licencja**: Przejrzyste zasady dotyczące lokalnego przechowywania danych (brak chmury/telemetrii, pełna prywatność) oraz warunki licencyjne oprogramowania.

## Import

Moduł **Import** w menu bocznym (sekcja Aplikacja) oraz przycisk **Importuj** na pasku etykiet umożliwia masowe wczytywanie produktów z plików CSV oraz arkuszy Excel (.xlsx, .xlsm, .xls):

- **Wczytywanie i obsługa wielolinii**: Parser obsługuje komórki wieloliniowe (standard RFC-4180), dzięki czemu długie opisy produktów nie dzielą wierszy.
- **Automatyczne czyszczenie HTML**: Znaczniki HTML (`<p>`, `<strong>`, `<span>`, `&nbsp;`) są automatycznie usuwane podczas ekstrakcji składników.
- **Inteligentne reguły ekstrakcji**:
  - _Cała wartość z pliku_ - bezpośrednie przepisanie kolumny.
  - _Wartość ręczna dla wszystkich_ - wpisanie stałego tekstu (np. `50g`) dla wszystkich importowanych etykiet.
  - _Tekst po frazie_ - pobranie tekstu po zadanym początku (np. `Skład:`).
  - _Tekst pomiędzy znacznikami_ - wycięcie tekstu pomiędzy początkiem a końcem.
  - _Wytnij początek / prefiks_ - usunięcie powtarzającego się przedrostka (np. `Herbata czarna `).
  - _Wybrane słowa / fragment_ oraz _Wyrażenie regularne (Regex)_.
- **Przewodnik i przykłady**: Przycisk **Instrukcja i przykłady** otwiera okno z gotowymi wzorcami konfiguracji dla popularnych typów produktów.
- **Podgląd na żywo**: Tabela próbki pierwszych 5 wierszy natychmiast przelicza reguły i weryfikuje poprawność kodów i nazw przed uruchomieniem importu.

## Dane

`%LocalAppData%\LabelDesk\Data`
