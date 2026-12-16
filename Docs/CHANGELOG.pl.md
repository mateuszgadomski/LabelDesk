# Dziennik zmian (Changelog)

## 1.0.2 - 2026-12-16

- Import: pliki CSV bez BOM zapisane w Windows-1250 (np. Excel w polskim Windows) zachowuja polskie litery (ą, ć, ę, ł, ń, ó, ś, ź, ż) zamiast zamieniac je na `�`
- Import: tekst CSV jest najpierw dekodowany jako scisly UTF-8, a na Windows-1250 przechodzi tylko gdy bajty nie sa poprawnym UTF-8; rozpoznawany jest tez UTF-16 BE z BOM
- Edytor ukladu: pola procentowe i rozmiar czcionki przyjmuja przecinek i kropke (`12,5` / `12.5`) niezaleznie od ustawien regionalnych Windows

## 1.0.1 - 2026-08-26

- Import: kreator, mapowanie, podglad i przyklady regul podazaja za jezykiem UI (EN/PL)
- Import: scenariusze i etykiety tutoriala ekstrakcji ladowane z lokalizacji zamiast na stale w PL
- Import: znaczniki zrodla w podgladzie oraz raport eksportu w aktywnym jezyku

## 1.0.0 - 2026-08-25

- **Pierwsze pelne wydanie publiczne** LabelDesk
- Pomoc: tematy przewodnika i Co nowego ladowane z `HelpContent/{en|pl}/*.json` (`HelpContentService` to lekki loader z cache i fallbackiem na EN)
- Edytor ukladu: tryby tresci w pionie (`Równo wszędzie` / `Równo między` / `Wokół`) zapisują się poprawnie po ponownym otwarciu szablonu
- Edytor ukladu: `LayoutEditorViewModel` podzielony na partials (Localization, Selection, Inspector, Persistence, Structure, Preview) oraz helper `LayoutPercentParsing`
- Utrzymywalnosc: `TypesViewModel` / `HelpViewModel` podzielone na partials; `LabelLayout` / `LayoutRow` / `LayoutElement` w osobnych plikach modelu; render markdown Pomocy w `HelpMarkdownRenderer`
- UI: paski przewijania sa trochę szersze (tor ~10px), latwiej je chwycic

## 0.4.0 - 2026-08-25

- Pola i szablony: rola `Dynamiczna` z `DynamicFieldService` (daty, offsety, losowy tekst/wzorce) oraz `DynamicFieldEditorDialog`
- Moduł Pomoc: przewodnik Master-Detail, Co nowego dla operatora oraz techniczny Devlog
- Motywy i UI: miekszy akcent `#2B88D8` w jasnym i ciemnym motywie
- Projektant ukladu: wycentrowane domyslne wiersze/pola, opcjonalne kreski wierszy, rozstaw w pionie (`Równo między` / `Wokół` / `Równo wszędzie`, Góra / Środek / Dół), marginesy wierszy wzgledem tresci, Auto wysokosc bez pustych linii
- Druk: etykieta termiczna jako ten sam raster WPF co podglad/PDF (`^GFA`) - polskie znaki i odstepy 1:1; zapasowy ZPL tekstowy UTF-8 (`^CI28`)
- Uklad druk/PDF: B/I z edytora szablonu dziala tez dla czcionek bez osobnego kroju Bold
- Kod kreskowy: wieksze, poltluste cyfry HRI pod paskami
- Edytor ukladu: odstepy wierszy/kolumn przyjmuja wartosci po przecinku (np. `0,5` / `1.5`)
- Druk / Import: pola dynamiczne pominiete w szybkiej edycji i mapowaniu kolumn; wyliczone wartosci w historii wydrukow

## 0.3.1 - 2026-08-11

- Drukowanie: wprowadzono bezramkowy, przezroczysty pływający widget HUD w tle (`CompactHudWindow`), zdejmujący standardowe obramowanie Windows i niezasłaniający oglądanego wideo
- Drukowanie: dodano globalny hook klawiatury (`GlobalKeyboardHookService`) przechwytujący szybkie serie znaków fizycznego skanera kodów kreskowych w tle bez pisania cyfr w przeglądarce czy odtwarzaczu
- Drukowanie: dodano przełącznik kłódki `[ 🔒 Lock ]` na widgetcie HUD umożliwiający korzystanie z pojedynczych klawiszy `E` i `B` globalnie w systemie oraz skrótów `Ctrl+E` / `Ctrl+B`
- Drukowanie: naprawiono ucinanie logu wydruku, zapewniając pełną wysokość i czytelność statusu na żywo (zielony znacznik z nazwą i kodem EAN lub czerwony przy błędzie)
- Drukowanie: zintegrowano dynamiczne przejście do edycji zmiennych (`E`) i automatyczny powrót do widgetu HUD po zatwierdzeniu druku
- Import: wprowadzono okno szczegółowego podglądu pełnego obiektu etykiety (przycisk "Podgląd pól" w tabeli próbki) prezentujące wszystkie wyekstrahowane pola, ich źródła i wartości
- Import: uporządkowano pasek podsumowania Krok 2 (usunięto zduplikowany przycisk poradnika, pozostawiając go w dedykowanym banerze wskazówek)
- Jakość: ujednolicono formatowanie łączników w całym interfejsie i dokumentacji zgodnie ze standardem ASCII `-`

## 0.3.0 - 2026-07-28

- Import: wdrożono moduł masowego importu produktów i etykiet z plików CSV oraz skoroszytów Excel (.xlsx, .xlsm, .xls)
- Import: wprowadzono obsługę wieloliniowych komórek CSV (standard RFC-4180), eliminując błędy dzielenia wierszy w plikach z opisami HTML
- Import: wprowadzono automatyczne czyszczenie kodu HTML (`<p>`, `<strong>`, `<span>`, `&nbsp;`) podczas ekstrakcji składników i opisów
- Import: wprowadzono inteligentny silnik reguł ekstrakcji tekstu (Smart Text Extractor) z obsługą wartości ręcznych dla wszystkich etykiet, wyciągania po frazie, pomiędzy znacznikami, wycinania prefiksów, limitu słów i regex
- Import: wyłączono z importu i zabezpieczono pola stałe szablonu (TypeConstant) z czytelnym banerem informacyjnym o stałej wartości
- Import: dodano okno poradnika i przykładów konfiguracji (przycisk "Instrukcja i przykłady") z gotowymi wzorcami dla herbat, kaw i produktów
- Import: dodano podgląd na żywo (Live Preview) na próbce danych w czasie rzeczywistym z natychmiastową walidacją kodów i nazw
- Import: wdrożono konfigurowalną strategię obsługi duplikatów kodów kreskowych (aktualizacja / pomijanie / zgłoszenie błędu)
- Import: wprowadzono pasek postępu z licznikiem wierszy, kartę podsumowania statystyk oraz szczegółowy dziennik operacji z eksportem do pliku
- Interfejs: wdrożono globalny mechanizm tekstu zastępczego (Placeholder / Watermark) we wszystkich polach tekstowych (np. "Szukaj po Id, kodzie, nazwie..." z ikoną lupy)
- Etykiety: zoptymalizowano pasek narzędzi – usunięto zbędny przycisk szukania i wprowadzono responsywne pole z lupą i placeholderem, całkowicie eliminując ucinanie przycisków
- Nawigacja: umieszczono pozycję "Import" w sekcji Aplikacja w menu bocznym oraz dodano skrót "Importuj" na pasku etykiet

## 0.2.18 - 2026-07-14

- Etykiety: dodano przyciski szybkiego wydruku (Drukuj) oraz eksportu do pliku (Pobierz PDF) na pasku narzędzi
- Etykiety: wprowadzono spójny podział paska narzędzi na logiczne grupy operacyjne (Drukuj / Pobierz PDF) oraz zarządzania (Dodaj / Edytuj / Klonuj / Usuń) z estetycznym separatorem
- Szablony: ujednolicono szerokość wskazówek nad podglądem etykiety do pełnej szerokości karty - wyeliminowano skakanie szerokości przy zmianie zaznaczenia
- Szablony: przeniesiono etykietę "Pole systemowe" do linii pod polem klucza, co zapewnia idealne wyrównanie kolumn i jednakową wysokość nagłówków
- Szablony: w edycji pól nagłówek z nazwą szablonu, wskazówką i przyciskiem "Dodaj pole" jest zawsze przypięty na górze, a przewodnik ról przeniesiono do prawego paska bocznego, zwalniając pełną wysokość na listę pól
- Szablony: ujednolicono styl wszystkich wskazówek (użycie standardowego komponentu MiniTip z nagłówkiem "Wskazówka:") oraz poprawiono formatowanie Markdown w treściach porad
- Szablony: ustalono stałą szerokość kolumny akcji w liście pól, zapewniając identyczną szerokość pól tekstowych dla pól systemowych i zwykłych
- Druk: wycentrowano i zoptymalizowano proporcje pulpitu druku ze stałą wysokością listy wydruków, całkowicie eliminując skakanie interfejsu przy dodawaniu kolejnych etykiet do historii sesji

## 0.2.17 - 2026-06-30

- Druk: automatyczne dopasowanie silnika druku – wysyła natywny ZPL do etykieciarek termicznych oraz wektorowy wydruk graficzny do standardowych drukarek biurowych (Epson, HP, Canon, A4, A6, PDF)
- Druk: wdrożono potok cichego wydruku graficznego dokumentów przez Windows PrintQueue i XpsDocumentWriter z zachowaniem skali 1:1
- Druk: zintegrowano przełącznik trybu edycji [E] bezpośrednio po prawej stronie pola kodu kreskowego z podświetleniem akcentem
- Druk: dedykowany, przestronny pasek wyboru liczby kopii ze stepperem, szybkimi presetami (1, 5, 10, 25, 50) i zapisem domyślnej ilości
- Druk: responsywny układ pulpitu i bezpośrednia obsługa rolki myszy w kolejce wydruków – pełna widoczność wszystkich pozycji i brak ucinania na małych ekranach/skalowaniu
- Ustawienia: ujednolicono szerokość i wygląd karty danych technicznych (3 spójne kolumny: silnik, status, aktywny format)
- Ustawienia: rozbudowano katalog presetów rozmiarów z podziałem na rolki termiczne i arkusze biurowe (Epson / A4 / A6)
- Druk: test wydruku w pełni obsługuje zarówno drukarki termiczne ZPL, jak i standardowe drukarki atramentowe/laserowe

## 0.2.16 - 2026-06-18

- Szablon: naprawiono zapamiętywanie autowysokości wiersza i marginesów przy zapisie oraz ponownym otwarciu projektu
- Szablon: autowysokość wiersza precyzyjnie uwzględnia wielowierszowy tekst (np. wieloliniowy skład) oraz zawijanie linii na podglądzie
- Szablon: poprawiono skalowanie marginesów elementu – od teraz proporcjonalnie skalują wysokość slotu zamiast dodawać % całej etykiety
- Szablon: ujednolicono metrykę podpowiedzi rozmiaru czcionki ("Max mieszczący się w linii: X pt") z algorytmem zawijania wierszy
- Szablon: scentralizowano klonowanie obiektów w modelach LabelLayout, LayoutRow i LayoutElement, zapobiegając gubieniu właściwości
- Druk: wyrazisty kafelek Trybu Edycji [E] z czytelnym stanem wizualnym (WŁĄCZONY / WYŁĄCZONY) i obsługą skrótu klawiszowego
- Druk: ustabilizowano układ ekranu drukowania – usunięto zewnętrzny scroll strony, a listę sesji zamknięto w dedykowanym kontenerze
- Druk: natywna inspekcja Win32 WorkOffline bezbłędnie wykrywa odłączone drukarki USB i zapobiega gromadzeniu zadań w buforze

## 0.2.15 - 2026-06-04

- Druk: dodano sekcję Kolejka i ostatnie wydruki z aktualizowanymi na żywo statusami (W trakcie druku, Wydrukowano, Błąd, W kolejce)
- Druk: wskaźnik diodowy drukarki dynamicznie sygnalizuje gotowość (zielony dla gotowej, czerwony przy braku/offline/błędzie)
- Druk: dedykowany przewijany kontener dla 10 ostatnich zadań z bezpośrednim odnośnikiem do pełnej Historii
- Druk: akcje 1-kliknięciem Drukuj ponownie oraz Edytuj i drukuj bezpośrednio z kart kolejki
- Druk: test wydruku precyzyjnie sprawdza istnienie, tryb offline oraz stan kolejki z czytelnym komunikatem błędu
- Druk: naprawiono widoczność liczby kopii przy starcie oraz poszerzono pole dla 4-cyfrowych nakładów
- Druk: kontekstowa widoczność przycisku druku – ukryty w szybkim trybie skanera i widoczny w trybie klawiatury

## 0.2.14 - 2026-05-22

- Druk: całościowy redesign głównego widoku drukowania – usunięto zagnieżdżone ramki i zbędne obramowania na rzecz nowoczesnej, przejrzystej karty
- Druk: wyeksponowany pasek skanowania kodu kreskowego ze zintegrowaną ikoną, przyciskiem akcji i znacznikiem klawisza Enter
- Druk: harmonijny układ opcji łączący interaktywny kafelek trybu edycji zmiennych [E] z jednolitym stepperem i przyciskami ilości
- Druk: przyciski szybkiego wyboru ilości (1, 5, 10, 25, 50) dynamicznie podświetlają aktualnie wybraną liczbę kopii
- Druk: pasek stanu drukarki ze wskaźnikiem diodowym (zielony/czerwony) oraz szybkimi akcjami druku testowego i ustawień
- Druk: odświeżone okno modalne edycji zmiennych przed drukiem z czytelną hierarchią typografii i edytorami pól

## 0.2.13 - 2026-05-10

- Układ: domyślne wyrównanie poziome dla nowo dodawanych elementów i wierszy to teraz Środek
- Układ: dodano niezależną kontrolę marginesów wiersza (Góra, Dół, Lewo, Prawo) w kompaktowej siatce 2x2
- Układ: dodano opcję automatycznej wysokości wiersza (Auto) dynamicznie wyliczanej z metryk czcionek i marginesów
- Układ: w inspektorze wiersza przeniesiono nazwę wiersza oraz wybór wyświetlanego pola na samą górę dla szybszej konfiguracji
- Układ: dodawanie nowego wiersza inteligentnie wybiera kolejne nieużyte pole tekstowe zamiast zawsze tworzyć kod kreskowy
- Układ: dodano wskazówkę MiniTip informującą, że edycja układu definiuje domyślny wygląd szablonu dla wszystkich etykiet
- Układ: uniezależniono rozmiar czcionki przedrostka od rozmiaru czcionki wartości pola przy renderowaniu PDF i edycji
- PDF: formatowanie Markdown (`**pogrubienie**`, `*kursywa*`, `__podkreślenie__`) jest poprawnie renderowane jako rzeczywiste style zamiast surowych gwiazdek
- ZPL: znaczniki Markdown są automatycznie usuwane z tekstu przed wysłaniem na fizyczne drukarki etykiet
- PDF i Podgląd: usunięto ucinanie tekstu przy małych wysokościach i zachowano 1:1 zgodność geometrii między podglądem a eksportem PDF

## 0.2.12 - 2026-04-28

- Druk: placeholder w polu kodu kreskowego jest teraz zawsze widoczny (nie znika po kliknięciu w pole)
- Druk: plakietkę trybu wejścia zastąpiono czystym tekstem ("Tryb: Skaner" / "Tryb: Klawiatura") bez ramki
- Druk: wiersz trybu edycji pokazuje wizualny klawisz [E], podświetla się akcentem gdy aktywny i jest w pełni klikalny
- Druk: ramka pola kodu kreskowego podświetla się akcentem po kliknięciu dla wyraźniejszego focusu
- Układ: inspektor wiersza zreorganizowany - "Ilość kolumn" przeniesiona na 1. miejsce, aktywna liczba kolumn jest wyróżniona
- Układ: kontrolka Ułożenie kolumn jest wygaszona, jeśli wiersz ma tylko 1 kolumnę
- Układ: dodano wskazówkę nawigacyjną w inspektorze wiersza jak kliknąć element, aby przejść do edytora
- Etykiety: poprawiono zmianę kodu kreskowego - stary plik magazynu jest poprawnie usuwany
- Dialogi: ostrzeżenie w oknach potwierdzenia zastąpiono subtelnym tłem bez ramki (styl inline notice)
- Etykiety: klonowanie etykiety blokuje zmianę szablonu, zachowując przynależność do pierwotnego szablonu
- Szablony: usunięcie szablonu posiadającego 0 etykiet trwale usuwa pliki szablonu z dysku i czyści stan roboczy
- Szablony: naprawiono powiadomienie widoczności kroku wzorcowej etykiety (krok 2 kreatora szablonu wyświetla się od razu)

## 0.2.11 - 2026-04-16

- Etykiety: dodano kolumnę Id (1, 2, 3...) w tabeli produktów oraz umożliwiono filtrowanie po numerze Id
- Etykiety: w oknie tworzenia produktu dodano listę wyboru szablonu (typu produktu), która dynamicznie aktualizuje pola formularza
- Etykiety: odblokowano możliwość zmiany kodu kreskowego podczas edycji etykiety wraz z czyszczeniem poprzedniego pliku magazynu
- Etykiety: dodano akcję Sklonuj etykietę umożliwiającą skopiowanie danych z unikalnym kodem i sufiksem (kopia)
- UI: ujednolicono terminologię w interfejsie użytkownika, komunikatach i dialogach (Typ -> Szablon, Produkt -> Etykieta)
- Wskazówki: dodano FormattedTextHelper parsujący pogrubienia Markdown w przewodnikach, banerach i mini-podpowiedziach
- Szablony: poprawiono wyrównanie edytora pól za pomocą 2-wierszowej siatki, dzięki czemu etykieta pola systemowego nie obniża pól wprowadzania
- Szablony: krok wzorcowego produktu inicjalizuje realistyczne wartości domyślne dla zdefiniowanych pól i używa właściwych nagłówków
- Wskazówki: pionowe panele podpowiedzi w prawym pasku rozciągają się na pełną wysokość i wyśrodkowują pozycje w pionie

## 0.2.10 - 2026-04-02

- Druk: przeprojektowano główny pulpit drukowania na wycentrowaną, przejrzystą kartę z wyeksponowanym polem skanera kodów kreskowych
- Druk: dodano interaktywną kartę wskaźnika trybu edycji zmiennych ze statusem, podpowiedzią i obsługą skrótu klawiszowego E
- Druk: dodano stepper ilości kopii z przyciskami + / -, bezpośrednim wpisywaniem oraz szybkimi presetami (1, 5, 10, 25, 50)
- Druk: dodano dolną belkę statusu drukarki z bezpośrednią akcją Druku testowego oraz odnośnikiem do Ustawień
- Drukowanie: usprawniono usługę wydruku RAW o weryfikację istnienia kolejki i obsługę stanów offline / błędów urządzenia
- Szablony: przywrócono pionowy panel podpowiedzi w prawym pasku podczas tworzenia szablonu i uproszczono etykietę przycisku na Dalej
- Okna modalne: usunięto ikony emoji z okien potwierdzeń, nadając im nowoczesny, profesjonalny wygląd
- Układ: dodano wskazówkę w inspektorze pola informującą o możliwości zwiększenia wysokości wiersza nadrzędnego przy długiej treści
- Szablony: usunięcie szablonu usuwa kaskadowo wszystkie powiązane z nim produkty oraz wyświetla czerwony baner ostrzegawczy z liczbą usuwanych pozycji

## 0.2.9 - 2026-03-22

- Szablony: przeprojektowano tworzenie szablonu na 3-krokowy kreator (Pola -> Wzorcowy produkt -> Układ), który automatycznie tworzy pierwszy produkt i podpina go jako podgląd na żywo
- Szablony: usunięto jaskrawe ramki zaznaczenia przy klikaniu w pola na liście oraz zmodernizowano przyciski zmiany kolejności i usuwania do estetycznych kontrolek 32 px
- Podgląd: podgląd układu szablonu automatycznie ustawia jako domyślne źródło pierwszy dostępny produkt danego typu
- Produkty: wprowadzono kontrolkę FormattedFieldEditor z modalnym edytorem formatowania dla nazwy produktu oraz wszystkich pól produktu w oknie tworzenia i edycji
- Układ: wybór lub zmiana klucza pola w inspektorze natychmiast odświeża listę dostępnych pól, właściwości inspektora (kod kreskowy / tekst / przedrostek) oraz podgląd etykiety bez konieczności przeładowywania widoku
- Podgląd: wartości stałych w podglądzie szablonu pobierają rzeczywiste wartości skonfigurowane dla danego szablonu zamiast przykładowych wartości domyślnych
- Okna dialogowe: dopasowano tła i typografię okien dialogowych (RichTextEditorDialog oraz ConfirmationDialog) do tokenów motywu aplikacji (WindowBackground, InputBackground, AppFont)
- Pola: zoptymalizowano kontrolkę FormattedFieldEditor – zastosowano jednolinijkowy, wygaszony podgląd bez pasków przewijania oraz ujednolicony przycisk „Formatuj” o wysokości 32 px
- Edytor tekstu: wyrównano pole edycyjne i podgląd naturalnie do lewej i do góry oraz zaktualizowano wskazówkę dotyczącą konfiguracji układu w szablonie
- Szablony: zablokowano edycję klucza i roli dla domyślnych pól systemowych (barcode, name) oraz dodano wskazówkę wyjaśniającą, że ich umieszczenie w układzie etykiety jest opcjonalne
- Okna dialogowe: dodano uniwersalne okno ConfirmationDialog z czytelnym opisem akcji, dedykowanym przyciskiem potwierdzenia oraz stylem ostrzegawczym
- Szablony: dodano modalne potwierdzenia przed usunięciem szablonu, klonowaniem szablonu oraz usunięciem pola
- Produkty: dodano modalne potwierdzenie przed usunięciem produktu
- Układ: dodano modalne potwierdzenia przed usunięciem wiersza lub pola z projektowanego układu
- Historia: dodano modalne potwierdzenia przed czyszczeniem całej historii lub uruchomieniem retencji

## 0.2.8 - 2026-03-12

- Wskazówki: dodano subtelną poziomą linię oddzielającą nagłówek z numerem kroku od kolumn wskazówek poniżej
- Okna dialogowe: dodano modalne okno RichTextEditorDialog z paskiem formatowania, dużym edytorem wielu linii, podglądem na żywo i wskazówką konfiguracji czcionek w układzie
- Układ: dodano wskazówkę kontekstową w inspektorze pola wyjaśniającą, gdzie formatuje się treść, akapity i wyróżnienia słów
- Układ: zgrupowano opcję „Wyświetlaj przedrostek” wraz z jej ustawieniami w dedykowanej karcie, która całkowicie ukrywa opcje przedrostka, gdy jest wyłączona
- Pola: wprowadzono mini edytor tekstu (FormattedFieldEditor) z obsługą wielu linii i paskiem szybkiego formatowania (pogrubienie, kursywa, podkreślenie, nowa linia) dla stałych, produktów i zmiennych
- Podgląd: rozszerzono renderer podglądu etykiety o interpretację i wyświetlanie formatowania tekstu oraz wielu linii
- Druk: dodano obsługę łamania linii w ZPL oraz czyszczenie znaczników przy generowaniu kodu dla drukarki
- Szablony: przejście do edycji pól automatycznie zapisuje robocze zmiany układu, chroniąc przed ich utratą

## 0.2.7 - 2026-03-02

- Wskazówki: dopracowano symetrię odstępów (14px) oraz idealne wyśrodkowanie pionowych linii rozdzielających w kolumnach banerów i nagłówkach
- Ustawienia: ujednolicono marginesy pionowe, nagłówki sekcji oraz odstępy między elementami we wszystkich zakładkach, eliminując skakanie zawartości przy przełączaniu
- Stylistyka: ujednolicono zaokrąglenia rogów (CornerRadius) we wszystkich listach, panelach, kartach oraz banerach wskazówek dla pełnej spójności z przyciskami
- Tabele: wyśrodkowano nagłówki kolumn oraz zawartość komórek w tabelach Historii oraz Etykiet (Produktów)
- Szablony: ustabilizowano stałą wysokość listy szablonów i przeniesiono akcje (Dodaj, Edytuj, Sklonuj, Usuń) do spójnego panelu bocznego
- Wskazówki: dodano pionową linię rozdzielającą między nagłówkiem a wskaźnikiem kroku w banerach poziomych
- Nawigacja: kliknięcie w zakładkę menu bocznego resetuje widok do etapu 1 (np. Szablony wracają do listy Przeglądu, Etykiety zamykają otwarty modal edycji)
- Szablony: zapisanie układu automatycznie przenosi z powrotem do widoku Szablony z zaznaczonym i podglądanym szablonem

## 0.2.6 - 2026-02-22

- Inicjalizacja: aplikacja startuje z czystą bazą (nie dodaje już domyślnego szablonu i produktu przy pierwszym uruchomieniu)
- Wskazówki: banery kroków wyświetlają najpierw nagłówek po lewej stronie, a badge postępu (Krok x z x) po prawej
- Tabele: naprawiono brakujące nagłówki kolumn w tabelach Historii oraz Etykiet (Produktów)
- Szablony: uproszczono role pól do Produkt, Zmienna oraz Stała w całym interfejsie i panelach wskazówek
- Szablony: poziome banery wskazówek otrzymały czytelne odstępy, pogrubione tytuły i symetryczne pionowe separatory (pomijane w ostatniej kolumnie)
- Szablony: wskazówki Krok 2 w edytorze układu opisują konkretne kroki (utwórz wiersz -> dostosuj wiersz/kolumny -> dostosuj element -> podgląd i zapis)
- Szablony: głównym przyciskiem edytora pól jest Kontynuuj, zapisujący zmiany w polach i przechodzący bezpośrednio do edycji układu
- Szablony: przycisk Dodaj pole przeniesiono do nagłówka sekcji pól, a wiersze pól zajmują pełną szerokość z przyciskami góra/dół/usuń
- Układ: ujednolicono marginesy i paddingi (12px) we wszystkich kartach Struktury, podglądu i inspektora
- Układ: panel akcji wierszy/elementów przylega do dołu kolumny z zachowaniem 10px odstępu od karty inspektora powyżej

## 0.2.5 - 2026-02-15

- Układ: Dodaj wiersz jest w stałym dolnym panelu akcji razem z przesuń/usuń wiersz/pole
- Szablony: baner wskazówek Kroku 2 na pełną szerokość; Edytuj pola obok Pobierz PDF (przy tworzeniu: Wróć do edycji pól)
- Układ: w inspektorze Pola klucz pola jest pierwszy; primary Dodaj wiersz jest pod niebieskim tytułem Układ z wskazówką po prawej (usunięto niebieskie CTA ze Struktury)
- Szablony: TipGuidePanel w trybie Rail trzyma postęp/tytuł nad listą wskazówek (pełna szerokość), żeby wskazówki Kroku 1 znów były czytelne; Banner nadal ma kompaktowy nagłówek obok zawijanych wskazówek
- Nawigacja: w ciemnym motywie nagłówki sekcji nie są już czarne (zmiana motywu nie przeładowuje stylów wspólnych); nagłówki mają osobny kolor i lekkie podkreślenie
- Układ: wielokrotny MiniTip pod Strukturą - krótka wskazówka pustego stanu, potem wskazówka o kliknięciu wiersza/pola do edycji; wskazówki podglądu używają tej samej kontrolki
- Szablony: wielokrotny TipGuidePanel (Rail z boku, Banner u góry); wskazówki Kroku 2 są banerem nad edytorem, żeby podgląd został widoczny
- Szablony: Kontynuuj do układu wymusza pusty układ nowego typu (bez obcych/seedowanych wierszy); tryb tworzenia pokazuje Krok 2 z 2 i ukrywa dane podglądu do czasu edycji istniejącego szablonu
- Szablony: wskazówki mają numerowane kółka w onboardingu nowego szablonu i myślniki we wskazówkach pól
- Nawigacja: pasek boczny w sekcjach Drukowanie (Drukuj, Historia), Zarządzanie (Szablony, Etykiety) i Aplikacja (Ustawienia, Pomoc)
- Szablony: nowy szablon startuje od pól systemowych; **Kontynuuj** zapisuje pola i otwiera pusty układ (bez seedowanych wierszy)
- Szablony: onboarding tworzenia to kompaktowy panel Krok 1 z 2; główna akcja to **Kontynuuj**
- Układ: pasek danych podglądu ściślejszy (źródło + wybór w jednym wierszu); popup otwiera się w górę; większy max płótna etykiety
- Układ: wejście do Edytora etykiety nie miga już pustym stanem - pomija przeładowanie gdy typ jest już załadowany, podmienia wiersze dopiero po danych i trzyma stały rozmiar płótna między podglądem a edytorem
- Szablony: wskazówki nowego szablonu to zwykły tekst (bez odznak); opisują pola -> Dalej: układ -> projekt -> zapis układu
- Szablony: główna akcja nowego szablonu to **Dalej: układ**
- Układ: CTA pustego układu to primary **Dodaj wiersz** pod Strukturą; wskazówka na płótnie wskazuje w lewo; po pierwszym wierszu krótka wskazówka konfiguracji
- Układ: popup danych podglądu niższy; Sortowanie i wyniki nie sklejają się; lista ma jawną etykietę
- Szablony: karta wskazówek dla nowego szablonu jest teraz wycentrowana pionowo, a ostatni krok pasuje do flow pustego układu po zapisie
- Ustawienia: usunięto prawą kartę z krokowymi wskazówkami, więc w Ustawieniach została tylko kolumna O aplikacji
- Układ: wybór danych podglądu otwiera się teraz jako popup, dzięki czemu podgląd etykiety ma więcej miejsca i nic nie jest ucinane
- Układ: filtrowanie danych podglądu przeniesiono do popupu, nad kontrolki wyboru, żeby karta podglądu została czystsza
- Nazewnictwo UX: główna akcja w podglądzie to teraz ogólne "Edytuj", akcja pola została skrócona do "Edytuj pole", tytuł trybu to "Edytor etykiety", a nazwę sekcji zmieniono z "Typy produktów" na "Szablony etykiet"
- Układ: po otwarciu listy źródła podglądu przycisk "Wybierz z listy" jest ukrywany i zostaje tylko akcja zamknięcia listy w panelu
- Układ: usunięto zbędny mini podgląd przedrostka w inspektorze
- Układ: "Wyświetlaj przedrostek" jest teraz pod standardowymi ustawieniami tekstu, a zaawansowane opcje przedrostka są zgrupowane w osobnej ramce
- Układ: ujednolicono wizual selekcji w podglądzie i Strukturze, więc kliknięcie wiersza lub pola nie zmienia już geometrii elementów (brak "skoku" UI); dodano subtelne przejścia i wyrównano timing/easing hover + selekcji między Strukturą a slotami podglądu
- Układ: dopracowano kontrast hover w ciemnym motywie dla celów selekcji w Strukturze/podglądzie, aby czytelność stanu aktywnego była tak samo dobra jak w jasnym motywie
- Nawigacja: zmieniono nazwę kategorii w lewym menu z "Typy" na "Szablony", aby była spójna z ekranem Szablony etykiet
- Układ: poprawiono UX selektora danych podglądu - wyszukiwanie jest jawne i otwiera listę po focusie, panel selektora ma stałą szerokość, a akcja potwierdzenia to "Akceptuj wybór"
- Układ: obszar danych podglądu został wizualnie oddzielony od bloku informacji o rozmiarze etykiety
- Układ: akcje edycji wiersza/pola (edytuj/przesuń/usuń) przeniesiono do stałej dolnej karty akcji poza scrollem inspektora; "Edytuj pole" jest nad akcjami usuwania
- Szablony/Układ: naprawiono błąd przy otwieraniu Szablonów, powodowany przez bindowanie między widokami w karcie akcji edytora układu
- Szablony/Układ: zastąpiono kontekstowe "Edytuj pole" w trybie układu ogólną akcją "Edytuj pola", aby wejście do zarządzania polami było zawsze dostępne bez zaznaczenia pola
- Układ: filtr danych podglądu ma teraz placeholder wewnątrz pola oraz licznik dopasowanych wyników obok sortowania
- UI: odświeżono akcent w jasnym motywie na mocniejszy, bardziej firmowy niebieski dla czytelniejszych akcji głównych, zaznaczeń i focusu
- Szablony: w Szczegółach typu usunięto inline kontrolki W górę/W dół/Usuń; kolejność i usuwanie są teraz prowadzone przez akcje układu w Edytorze etykiety
- Szablony: nowy flow tworzenia szablonu startuje od Pól z ustrukturyzowaną kartą onboardingową (wskazówki krok po kroku) i jasną akcją "Przejdź do układu"
- UI: dodano wspólny styl kart krokowych (odznaka + wiersze treści), aby ujednolicić rytm onboardingów i wskazówek między ekranami
- Układ/Ustawienia/Szablony: treści onboardingowe i pomocnicze korzystają teraz z jawnych kart Krok 1/2/3(4), co daje w pełni krokowy flow dla operatora
- UI: domknięto rytm wizualny kart krokowych przez wspólny styl wiersza i stałą szerokość odznaki, co wyrównuje układ między ekranami
- Pomoc: prefiksy kategorii w changelogu używają teraz koloru akcentu w jasnym motywie, dzięki czemu nie znikają na biało
- Ustawienia: karty prowadzenia krokowego przeniesiono do prawej kolumny nad "O aplikacji", aby główny obszar edycji był czystszy
- UI: zaznaczone zakładki w jasnym motywie mają teraz biały tekst na niebieskim tle aktywnym, co poprawia kontrast
- UI: zaznaczone zakładki w jasnym motywie mają teraz ciemny tekst na niebieskim tle aktywnym, zgodnie z aktualną preferencją kontrastu
- Układ: podgląd źródła danych został skompresowany do jednego wiersza, żeby nie zabierał wysokości samemu podglądowi etykiety

## 0.2.4 - 2026-02-08

- Układ: wybór danych podglądu przebudowano pod węższe okna - wybrane źródło jest w osobnej linii, a przycisk listy ma pełną szerokość pod nim
- Układ: pola tekstowe mają teraz bardziej zaawansowane opcje przedrostka: opcjonalny dwukropek ':', przedrostek w nowej linii i niezależne ustawienia czcionki przedrostka (rodzina, rozmiar, pogrubienie, kursywa, podkreślenie)
- Układ: kontrolki wyrównania tekstu (lewo/środek/prawo + pion) są teraz w bloku formatowania tekstu, co upraszcza edycję
- Układ: karty Struktury nie pokazują już dodatkowych linii meta pod wierszami/polami i mają nad sekcją wskazówkę użycia
- Układ: finalne dopracowanie edytora przedrostka - bardziej kompaktowe odstępy, przełączniki stylu B/I/U i mini podgląd przedrostka na żywo
- Układ: mini podgląd przedrostka ma teraz mocniejszy kontrast w ciemnym motywie, co poprawia czytelność dłuższych wartości
- Układ: selektor źródła podglądu ma teraz sortowanie po Nazwie/Kodzie, stronicowanie dla długich list oraz skróty klawiaturowe (Enter zatwierdza, Esc zamyka)
- Układ: wybór danych podglądu nie pokazuje już stale widocznego pola tekstowego; lista źródeł i filtry otwierają się na żądanie po kliknięciu dedykowanego przycisku
- Układ: podgląd może teraz korzystać z realnego produktu wybranego dla aktywnego typu (z filtrowaniem po nazwie/kodzie), dzięki czemu płótno i PDF pokazują rzeczywiste wartości zamiast tylko próbek
- Układ: wykrywanie duplikatu w opcji Wyświetlaj przedrostek jest teraz odporne na separatory `:`, pełnoszerokie `：` i myślniki oraz nie dopisuje prefiksu, gdy wartość jest już samą etykietą pola
- Układ: usunięto niespójne śródnagłówki w inspektorze ("Margines elementu", "Rozmiar i wyrównanie", "Edycja"), aby hierarchia sekcji była płaska i przewidywalna
- Układ: Klucz pola działa teraz tylko jako selektor (bez ręcznego wpisywania)
- Układ: przełączniki stylu tekstu mają kompaktowe ikonki B/I/U z etykietami pomocniczymi, co poprawia czytelność w jednym wierszu
- Układ: opcja Wyświetlaj przedrostek jest pokazana w osobnej linii, bez tłoku i zawijania
- Układ: sekcja Rozmiar i wyrównanie ma osobny nagłówek, spójny z sekcją Margines elementu
- Układ: usunięto wskazówkę pod polem szerokości pola (% wiersza), żeby panel był czystszy
- Układ: naprawiono formatowanie opcji Wyświetlaj przedrostek - wartości z separatorem (także ze spacjami lub pełnoszerokim dwukropkiem) nie dostają podwójnego prefiksu

## 0.2.3 - 2026-02-01

- Układ: dopracowano wizualnie drzewo Struktury (czytelniejszy aktywny tekst/meta i równiejszy rytm kart Układ/Wiersz)
- Układ: karty inspektora i etykiety pól korzystają teraz ze wspólnych styli, co utrzymuje spójność odstępów i rytmu wizualnego w sekcjach Układ/Wiersz/Pole
- Układ: sekcje inspektora Układ/Wiersz/Pole mają teraz ujednolicony, kartowy układ; grupy marginesów są pokazywane na początku (gdzie dotyczy), a pola rozmiaru i wyrównania są rozmieszczone według tego samego wzorca
- UI: zaznaczone zakładki w Ustawieniach i Pomocy używają dedykowanych kolorów motywu (tło/tekst/podkreślenie), co poprawia kontrast w jasnym motywie i czytelność w ciemnym
- Pomoc: środkowa linia osi czasu ma większy odstęp po bokach; prefiksy kategorii są wyróżnione kontrastowym tekstem inline, bez rozjechania linii w ciemnym motywie
- Układ: edytory marginesów w sekcji Układ i Pole przebudowano na kompaktowy układ 2x2 (Góra/Dół/Lewo/Prawo)
- Układ: usunięto notkę o kursywie pod polami wyboru stylu czcionki w edycji pola
- UI: zakładki w Ustawieniach i Pomocy mają teraz bardziej płaski, bezramkowy wygląd; aktywna zakładka jest oznaczona subtelnym tłem i dolnym podkreśleniem kolorem akcentu
- Pomoc: renderer markdown obsługuje teraz formaty inline `**pogrubienie**` i `` `kod` `` obok nagłówków/list/bloków kodu
- Pomoc: zakładka changeloga ma układ osi czasu z datami wydań i grupowaniem wpisów
- Pomoc: oś czasu changeloga ma mniejszy lewy odstęp i wyróżnia prefiksy wpisów, np. `UI:` i `Pomoc:`
- Proces: nowe zmiany widoczne dla użytkownika trafiają do nowej sekcji wersji zamiast dopisywania do poprzedniego bloku release

## 0.2.2 - 2026-01-25

- UI statusu: potwierdzenia i błędy są ujednolicone do wspólnej dolnej linii statusu przy akcjach; usunięto duplikat statusu z Edytora układu
- Czas statusu: dolna linia statusu znika automatycznie (sukces ok. 4 s, błąd ok. 9 s) i nie wraca bez nowego komunikatu
- UI: w jasnym motywie niebieski Accent jest jaśniejszy i lepiej pasuje do ciemnego tekstu
- UI: w jasnym motywie niebieski Accent dodatkowo zmiękczony; zaznaczone elementy mają ciemny tekst dla mniejszego zmęczenia kontrastem
- Pomoc: render Markdown ma czytelniejszą hierarchię nagłówków, odstępy list i bloki kodu w czytniku aplikacji
- Wspólny chrome strony: tytuł/opis u góry; dolny pasek Wstecz / status / główne akcje
- Edytor układu: hierarchia Układ > Wiersz > pole; ↑↓←→ pod podglądem; dodaj pole pod podglądem; opcjonalna nazwa wiersza; wskaźnik niezapisanych zmian nad podglądem; odstęp wierszy + odstęp kolumn
- Ustawienia: 2 kolumny; zakładki Drukarka i etykieta / Wygląd / Wejście / Dane; karta O aplikacji (autor, GitHub placeholder, Co nowego, licencja) po prawej
- Pomoc: zakładka Licencja (MIT; pełny tekst EN, PL podsumowanie + treść EN)
- Szablony: Sklonuj/Usuń z ikonami; ikony na zaznaczonym polu; wskazówki zawsze w edytorze pól
- Podgląd edytora układu ma własne pędzle motywu (Dark bez fallbacku na biel)
- UI: wspólne tokeny odstępów (`PagePadding`, `PageFooterGap`, `ColumnGap`, …); więcej powietrza nad stopką akcji i pod treścią / O aplikacji; kafelki kolumn od lewej jak reszta pól
- Układ: czcionka + pogrubienie/podkreślenie (kursywa głównie na podglądzie); skala podglądu jak druk; maksymalny sugerowany rozmiar czcionki na pole
- Układ: Zapisz układ wygaszony bez zmian; krótka wskazówka („Niezapisane zmiany”) obok Zapisz
- Ustawienia: karta O aplikacji wycentrowana w swojej kolumnie
- Układ: pod podglądem bieżący rozmiar etykiety (mm + DPI) oraz link do ustawień (otwiera Drukarka i etykieta)
- Układ: usunięto długą wskazówkę o marginesach z panelu Edycja
- Układ: opcje wyrównania przetłumaczone (Lewo/Środek/Prawo)
- Układ: pola tekstowe mogą pokazywać przedrostek z nazwy wyświetlanej (**Wyświetlaj przedrostek**, domyślnie TAK) na podglądzie i druku
- Układ: margines elementu osobno góra/dół/lewo/prawo; usunięto wskazówkę o kursywie
- Układ: wybór czcionki z zainstalowanych rodzin Windows (Arial, …); podgląd pokazuje prawdziwy krój; ZPL nadal ^A0
- Układ: wpisywanie rozmiaru czcionki nie skacze na 6 przy każdej cyfrze; max-fit z wysokości wiersza druku (z zapasem)
- Układ: podgląd kodu kreskowego rysuje prawdziwe paski EAN-13/Code128 z tym samym sizingiem modułów co ZPL
- Układ: **Pobierz PDF** eksportuje prawdziwą stronę 1:1 (rozmiar z Ustawień @ DPI) i otwiera plik
- Układ: kod kreskowy skaluje szerokość modułu do marginesów bocznych (bez ucinania w typowych przypadkach)
- Układ: wiersz **Szerokość (%)** + **Wyrównanie wiersza** (Lewo/Środek/Prawo) - krótki wiersz nie musi zajmować całej szerokości treści
- Układ: wiersz **Ułożenie kolumn** (Wypełnij / Od lewej / Do środka / Od prawej / Równo między / Wokół / Równo wszędzie)
- Układ: pole **Szerokość (% wiersza)** (0 = auto); przy kilku polach szerokości są klamrowane bez nakładania
- Układ: pole **Poziomo** + **Pionowo** (Góra/Środek/Dół) - to samo na podglądzie, ZPL i PDF
- Układ: **Treść w pionie** (Góra/Środek/Dół) pakuje cały stos wierszy; podgląd, ZPL i PDF współdzielą te same Y%
- Układ: Struktura z wyraźnymi kolorami Układ/Wiersz/Pole (light i dark); kafelki kolumn od lewej; cieńszy scrollbar z widocznym torem
- Układ: przerywany margines poza polami (bez przecinania); wskazówka bezpośrednio nad płótnem podglądu
- Układ: większy odstęp przerywanej ramki od treści, żeby nie nachodziła na pola
- Układ: Struktura - wiersze w karcie Układu (ramka kolorem); nazwa Układu wycentrowana; bez selektora pól przy wierszu; niedostępne akcje znikają; Dodaj wiersz w Edycji
- Układ: marginesy osobno góra/dół/lewo/prawo; do 4 kolumn w wierszu
- Układ: drzewo struktury (karty wierszy); wskazówka nad podglądem; akcje Edycja w prawym panelu (przesuń/usuń/dodaj); przerywany margines nad polami; etykieta demonstracyjna z nazwami wierszy + wycentrowany tytuł/producent
- Paski przewijania: cienki nowoczesny tor + suwak; widoczna rynna w jasnym i ciemnym motywie

## 0.2.1 - 2026-01-18

- Szablony: przegląd z dużym podglądem; **Edytuj pola** / **Edytuj układ**; role PL; Id numeryczne (`1`, `2`, …); demonstracyjny produkt zachowuje Id `Tea`
- Układ: edytor wierszy/kolumn (Y%/Wysokość%, 1-3 kolumny); margines % per typ; wersja robocza do **Zapisz układ**; podgląd z rozmiaru Ustawień + wartości przykładowe
- Układ: margines elementu w slocie; wyrównanie Center/Right w obszarze treści
- Druk: przycisk **Drukuj** + Enter; w Ustawieniach **Wprowadzanie kodu** Skaner vs Klawiatura
- Pola tekstowe: czcionka i padding TextBox/ComboBox dopasowane do wysokości 32px

## 0.2.0 - 2026-01-10

- Lokalizacja w `Localization/{en|pl}/*.json` (pliki per obszar UI); `ErrorKeys` + `UiStatus` dla błędów i statusów
- Pomoc: instrukcja, dziennik zmian i bezpieczeństwo w jednym miejscu (EN/PL)
- Zarządzanie: panel typów (Wszystkie + liczniki) z filtrowaniem i wyszukiwaniem
- Druk: ilość wraca po sukcesie; skaner HID trafia do kodu nawet z fokusu na ilości; **E** włącza tryb edycji
- Motywy: Fluent dark/light; spójna wysokość kontrolek; custom paski przewijania; błędy w kolorze ostrzeżenia
- Rozszerzone presety etykiet (m.in. 58x60 i popularne formaty PL/EU)
- Historia: czyszczenie całej historii na ekranie Historia; retencja nadal w Ustawieniach
- Polityka dokumentacji: USER_GUIDE EN/PL + CHANGELOG (+ security/i18n gdy trzeba) przy każdej zmianie zachowania

## 0.1.0 - 2026-01-02

- Pierwszy MVP LabelDesk: demonstracyjny zestaw danych, potok druku, Zarządzanie/Druk/Historia/Typy/Układ/Pomoc/Ustawienia
- Teksty interfejsu EN/PL i instrukcje
- Lokalny magazyn JSON + placeholder bazy w Ustawieniach
- Presety rozmiarów etykiet + własne rozmiary
- Licencja MIT, CONTRIBUTING, SECURITY, CI GitHub Actions, EditorConfig
