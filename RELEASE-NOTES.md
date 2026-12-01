# 0.2.20 — kolumny raidu według miejsc w składzie

- Obsługa pojedynczej listy raidu o pojemności dziesięciu miejsc: Party 1 korzysta z miejsc 1–5, Party 2 z miejsc 6–10. Puste miejsca i zmiany kolejności DPS/HPS nie przenoszą graczy między kolumnami. Wymagana kompletna lista własnej grupy z bieżącej instancji; nieobsługiwane warianty zachowują opis Ranking.
- Podział działa także przy mniej niż sześciu aktywnych uczestnikach oraz wtedy, gdy właściciel licznika nie ma obrażeń ani leczenia w pomiarze. Numer Party 2 pozostaje zachowany, gdy tylko ta część składu ma wyniki.
- Historia wersji 2 wykorzystuje zapisane miejsca i skład. Starsze wpisy bez składu nadal nie otrzymują wymyślonych party. Zachowany odczyt uczestników, CP, energia, wygląd i blokada kliknięć.
- 537 testów; scenariusze obejmują dekodowanie dziesięciu miejsc i wakatów, zapis/odczyt historii, zmianę party, nieobecny wpis właściciela, zmiany rankingu, identyczne nazwy z różnych serwerów i odrzucanie niekompletnych lub obcych list. Podgląd WPF sprawdzony w dziewięciu rozmiarach oraz dla obu trybów pomiaru. Zgodność zakresów miejsc z podgrupami widocznymi w grze wymaga porównania w raidzie.

# 0.2.19 — ciągły pomiar na manekinach

- Cele oznaczone w katalogu jako manekiny nie kończą pomiaru po komunikacie śmierci, zerowym HP, odnowieniu HP ani wyjściu celu z walki. Kolejne uderzenia i DoT pozostają w tej samej sesji, również po zastąpieniu obiektu nowym rozpoznanym manekinem.
- Zachowane obrażenia, wspólny czas, DPS uczestników i leczenie. Ręczny reset działa; bezczynność używa dłuższego limitu, domyślnie 30 s. Atak na zwykłego przeciwnika zamyka trening i rozpoczyna oddzielny pomiar.
- Zwykli przeciwnicy nadal kończą walkę na śmierci; martwe zwykłe cele nie dopisują późniejszych DoT. Dla manekinów nie wyświetlamy przewidywania zabicia. Ich rozpoznanie może pozostać w cache mimo technicznego HP 0.
- 526 testów, w tym dziesięć scenariuszy treningowych; dziewięć z nich odtwarzało błąd na poprzednim kodzie. Diagnostyka sesji zawiera identyfikator pomiaru oraz liczniki zignorowanych zdarzeń manekina. Sprawdzenie aktualnych pakietów gry pozostaje do wykonania przed publikacją.

# 0.2.18 — przezroczystość, blokada kliknięć i menu Aurum

- Ustawienia licznika w menu ⋮, menu głównym Aurum i zasobniku. Suwak przezroczystości tła 0–90%, podgląd na żywo i zapamiętywanie; tekst i wyniki pozostają nieprzygaszone.
- Mała kłódka przed energią blokuje interakcję z licznikiem i przepuszcza wejście do okna pod nim. Osobna mała powierzchnia odblokowania pozostaje klikalna; dodatkowo Ctrl+Shift+L i opcja w zasobniku. Stan jest zapamiętywany. Bez dużego przycisku blokady w ustawieniach.
- Własne ciemne menu WPF ze złotymi akcentami, bez systemowego jasnego pola ikon i checkboxa. Zachowane historia, reset, party/ranking i limit energii.
- Sprawdzone natywne wskazywanie okna innego procesu pod zablokowanym panelem, kłódka, przenoszenie, ukrycie/pokazanie, odblokowanie, start z blokadą i przezroczystość ograniczona do tła. Szczegóły: METER-APPEARANCE.md.

# 0.2.17 — skład party i historia

- Zachowanie klucza party, slotów, pojemności i instancji z istniejącego czytnika listy składu. Historia wersji 2 zapisuje te informacje razem z walką, zamiast używać składu z innej, późniejszej sesji.
- Osobne potwierdzone listy party sterują przynależnością do kolumn; DPS/HPS ustala kolejność tylko wewnątrz party. Numeracja w Aurum zaczyna się od własnego party. Uczestnicy bez potwierdzonego przypisania mają osobny podpis.
- Starsza historia i płaska lista całego force pozostają wyraźnie podpisanym rankingiem. Nie dzielimy globalnych slotów co pięć bez potwierdzenia ich znaczenia.
- Lokalna, ograniczona diagnostyka wiadomości składu umożliwia porównanie odczytu z rzeczywistymi podgrupami. Pełne potwierdzenie bieżącego wariantu pakietów wymaga testu dwóch party w grze. Szczegóły: RAID-PARTIES.md.
- Testy obejmują zmianę rankingu bez zmiany party, HEAL, starszą historię, zapis/odczyt danych składu, sloty, niepewne dane, wczytywanie mapy i odrzucanie obcych list. Podgląd WPF sprawdzono w dziewięciu rozmiarach oraz z odmienną przynależnością party i kolejnością DPS.

# 0.2.16 — automatyczne kolumny w węższym liczniku

- Dla więcej niż pięciu uczestników dwie kolumny rankingu mogą pojawić się już od około 500 px szerokości okna, zamiast wymagać ponad 600 px. Węższe kolumny korzystają z istniejącego kompaktowego wiersza; łączne obrażenia pozostają w podpowiedzi.
- Poprzednia długa lista i jej pasek przewijania nie blokują przejścia do układu kolumn. Faktyczna szerokość obszaru widocznego nadal wyznacza szerokość wierszy.
- Zachowane odstępy, nagłówek, wybór DPS/HEAL i przełącznik kolumn w menu. Etykiety oznaczają zakresy rankingu, bez przypisywania niepotwierdzonych podgrup raidu.
- 501 testów silnika oraz dziewięć wariantów WPF z 5–24 uczestnikami. Sprawdzone dwie kolumny w węższym oknie, liczby bez obcięcia, zmiana szerokości po pojawieniu się przewijania i ręczny przełącznik układu.

# 0.2.15 — ikony gry i zapis energii

- Ikony klas z gry zastępują własne symbole Aurum. Współdzielone obrazy są wczytywane raz, poza odświeżaniem rankingu. Kolory pasków klas pozostają.
- Stopka używa ikony Odyle i zapisu `podstawowa(+doładowana)/limit`, z turkusowym składnikiem doładowanym. Zera są wyświetlane; nieznany odczyt pozostaje kreską.
- Limit podstawowej energii można ustawić prawym przyciskiem przy liczniku: 560, 840 lub nieustalony. Bez przypisywania każdemu kontu tego samego limitu; obecny dekoder nie potwierdza członkostwa.
- Zachowane dotychczasowe zasady odczytu energii. Pierwszy odczyt nadal wymaga odpowiedniej wiadomości serwera; zmiana wyglądu nie rozwiązuje braku takiej wiadomości.
- 501 testów silnika i sprawdzenie WPF w sześciu rozmiarach, z 5–24 graczami: ikony klas i Odyle, kolory, oba składniki energii, zera i nieustalony limit; nagłówek nadal zajmuje 27 px.

# 0.2.14 — trwały stan energii między mapami

- Energia jest osobnym saldem przypisanym do nazwanej postaci, potwierdzanym bezpośrednim rekordem serwera. Nie korzysta z przejściowej identyfikacji aktora używanej przez licznik walki.
- Zmiana mapy, ID obiektu, brak numeru serwera i późniejsze uzupełnienie danych nie kasują potwierdzonego salda. Powrót poprawnej tożsamości może przywrócić widoczność zachowanego odczytu.
- Inna postać lub inny potwierdzony serwer nie wyświetla poprzedniego salda. Nowa pełna lista zasobów zastępuje dane i czeka na własny rekord postaci, bez arbitralnego limitu czasu wczytywania.
- Wygląd pozostaje bez zmian: ikona i liczba w lewym dolnym rogu, rozbicie po najechaniu.
- 501 testów, w tym trzy regresje, które zawodziły na poprzednim kodzie: zmiana aktora przy nieznanym serwerze, późniejsze potwierdzenie serwera i trwałe usunięcie salda przez przejściową tożsamość. Szczegóły w ENERGY.md.

# 0.2.13 — zachowanie energii podczas wczytywania

- Naprawiono gubienie poprawnej energii między listą zasobów, kolejnymi powiadomieniami mapy i rozpoznaniem postaci. Lista początkowa czeka na potwierdzenie właściciela do 30 s; samo powiadomienie mapy po 2 s już jej nie kasuje.
- Chwilowy brak ruchu sieciowego podczas ładowania ukrywa wartość, ale nie usuwa oczekującego odczytu. Potwierdzona energia innej postaci nadal nie jest przenoszona.
- Diagnostyka podaje przyczynę ostatniej zmiany stanu. 493 testy, w tym odtworzenie utraty odczytu 0 + 655 przed poprawką i przejście testu po niej.

# 0.2.12 — energia na dungeony

- Sama ikona energii i liczba w lewym dolnym rogu DPS metera, bez etykiety: suma energii Odyle podstawowej i doładowanej. Podpowiedź pokazuje oba składniki i czas potwierdzenia przez serwer.
- Odczyt zasobu 60000001 z pełnej listy 0B 61 i zmian 0C 61. Walidacja identyfikatora, masek, wartości, długości, varintów i niejednoznacznych wpisów. Zera są poprawnym odczytem; nieznany stan to „—”.
- Stan dotyczy aktualnej postaci i sesji, niezależnie od wybranej historii walki. Bez OCR, zgadywania regeneracji i przenoszenia zapisu energii między uruchomieniami. Podczas zmiany tożsamości poprzedni wynik jest ukrywany.
- Pierwszy odczyt wymaga listy lub zmiany zasobu wysłanej przez serwer; przy starcie Aurum po zalogowaniu może być potrzebne jednorazowe ponowne wejście na postać.
- 491 testów: udokumentowany publiczny pakiet logowania, zmiany/zera, pakiety błędne i obce zasoby, stare aktualizacje, ponowne rozpoznanie i zmiana postaci. Stopka WPF sprawdzona w sześciu rozmiarach z 5–24 graczami. Bieżący odczyt wymaga potwierdzenia w grze.

# 0.2.11 — jednoliniowy ranking

- Jeden wiersz na gracza: własny symbol klasy, jasny nick, zaokrąglone CP, łączne obrażenia/leczenie, złoty DPS/HPS i udział %. Wartości mają stałe, wyrównane kolumny.
- Delikatny pasek w kolorze klasy w tle zamiast oddzielnych kafelków. Własna postać oznaczona złotą krawędzią. Symbole ośmiu klas to współdzielone, zamrożone rysunki wektorowe Aurum.
- Zachowane wiersze 28 px, przerwy 4 px i nagłówek 27 px. W bardzo wąskim oknie łączne obrażenia/leczenie dostępne w podpowiedzi; nick, CP, tempo i udział pozostają widoczne.
- Czytelne kolumny rankingu mają minimum 300 px, więc dwie kolumny pojawiają się od około 612 px szerokości okna. To nadal zakresy rankingu, bez przypisywania niepotwierdzonych podgrup raidu.
- Podpowiedzi umiejętności pokazują też pełną klasę i CP. Historia, suma drużyny, tryb HEAL, przenoszenie i reset zachowane.
- WPF: sześć wielkości, 5–24 graczy, wyrównanie w jednej linii, brak uciętych liczb, odstępy, współdzielone ikony, zmiana szerokości, stabilność wierszy i reset. Testy silnika: 466.

# 0.2.10 — kompaktowy licznik i kolumny

- Cały nagłówek w jednym pasku: ikona, DPS/HEAL, nazwa walki, łączny wynik Σ …/s, czas i menu ⋮. Zajmuje 27 px z górnym odstępem i separacją: 9,65% przy minimalnej wysokości okna 280 px, mniej w wyższym oknie.
- Historia, reset i układ w menu ⋮. Łączne obrażenia/leczenie, stan walki i szacunek zabicia w podpowiedzi nagłówka; pełna nazwa bossa po najechaniu na nazwę. Przeciąganie paska i podpowiedzi umiejętności zachowane.
- Mniejsze czcionki i wiersze 28 px z przerwą 4 px między graczami. Bez dużego logo i osobnych wielowierszowych paneli nad listą.
- Dla ponad 5 graczy w szerszym oknie: kolumny rankingu do 5 osób; automatycznie mniejsze bloki, jeśli dzięki temu wynik mieści się bez przewijania. Przełącznik w ⋮ zapamiętuje wybór. Dekoder nie potwierdza podgrup raidu, więc etykiety pokazują zakresy rankingu, nie fikcyjne grupy.
- Pomiar rzeczywistych kontrolek WPF dla 5, 10, 12 i 24 graczy w sześciu rozmiarach. Sprawdzone widoczne wiersze, brak pominięć/duplikatów, suma DPS, HEAL, reset i stabilność kontrolek podczas odświeżania. Wąskie okno zachowuje przewijanie, jeśli cały skład nie mieści się na wysokość.

# 0.2.9 — aktualizacje przy starcie i łączny DPS

- Sprawdzanie aktualizacji w tle sekundę po pierwszym otwarciu Aurum, następnie co godzinę. Przełącznik automatycznego sprawdzania pozostaje w menu Aktualizacje.
- Własny, niemodalny komunikat z numerem nowej wersji i przyciskiem do aktualizacji; działa także bez banerów powiadomień Windows. Obejmuje wersję już pobraną przed uruchomieniem. Raz na wersję podczas sesji, bez przerywania walki automatycznym restartem.
- W liczniku nowy pasek PARTY DPS: suma odczytanych obrażeń śledzonych uczestników / wspólny czas walki. Zachowane łączne obrażenia i wyniki indywidualne. Tryb HEAL pokazuje analogicznie PARTY HPS.
- Wynik działa dla aktualnej, ostatniej i wybranej zapisanej walki; solo pokazuje własny DPS, reset zeruje pasek. Korzysta z istniejącego zakresu party/force i uczestników instancji.
- 466 testów; sprawdzenie sumy DPS względem uczestników, wspólnego czasu, bezczynności, historii, solo i powiadomień bez duplikacji. Podgląd WPF w standardowej i minimalnej szerokości.

# 0.2.8 — BiS w Genus Insight

- Pets → Genus Insight: podpowiedzi obok rollowanych statystyk, automatycznie dla aktywnej klasy i tablicy. PvE DPS, 8 klas, 5 rodzajów, 360 celów.
- ✓ wskazuje odczytany typ statystyki zgodny z planem, ≈ dobrą alternatywę. Wartości rolla i limity statystyk oceniaj osobno. Brak zgadywanego ✓ przy niepewnym odczycie.
- Rozróżnienie m.in. pozycji Assassina/Templara, Double Chance tylko na Special 4 i statystyk ograniczonych do jednego rodzaju przeciwników.
- Wspólny przełącznik: Aurum → BiS sprzętu, arkan i petów. Genus uruchamia się automatycznie w jego zakładce; Ctrl dla sprzętu pozostaje.
- Odczyt wyłącznie małych obszarów menu, asynchroniczny OCR i kontrola obrazu co 100 ms. Własne podpowiedzi leżą poza analizowanym obszarem. Zmiana rolla, zamknięcie menu i utrata aktywności gry ukrywają stare wyniki.
- 453 testy; kontrola legalności celów, 720p–2160p, rozróżniania statystyk i brakujących wierszy. OCR, układ i kontrolę pamięci obrazu sprawdzono na zrzucie Fera/Chanter 1080p. Pełne sprawdzenie przełączeń pięciu tablic na żywo pozostaje do wykonania.

# 0.2.7 — stabilna baza, CP i szacowany czas zabicia

- Powrót do kodu stabilnej wersji 0.2.6. Eksperymentalny asystent bossów z 0.2.7-beta nie jest uruchamiany w tym wydaniu.
- Naprawiono odczyt CP odwiedzających z innych serwerów: aktualny świat nie musi być ich serwerem macierzystym. Walidacja znacznika zapobiega przesunięciu liczby o bajt i utracie dalszych członków grupy.
- Pod nazwą bossa pojawia się „≈ 01:25 do zabicia”. Szacunek wynika z aktualnego tempa ubywania jego HP z ostatnich około 10 s; nie zalicza obrażeń zadanych addom.
- Minimum 3 s danych, wygaśnięcie po utracie świeżych odczytów/zatrzymaniu utraty HP, ponowne zbieranie próbek po leczeniu i resecie. Brak przewidywania dla zapisanej lub zakończonej walki.
- 431 testów. Poprawka wariantu protokołu sprawdzona na syntetycznych rekordach odwiedzających; pełne potwierdzenie CP na bieżącym kliencie wymaga kolejnej grupy.

# 0.2.6

- Nowy tracker petów: automat dla wszystkich poniżej MAX lub własna zapamiętana lista wybierana przyciskiem +.
- Filtr aktualnej krainy, konkretnego regionu albo wszystkich krain; portrety, poziomy, licznik dusz i suma pozostała do MAX.
- Ukończony pet automatycznie znika z listy. Tracker korzysta ze wspólnego postępu petów, bez OCR i drugiej sesji przechwytywania.
- Kliknięcie peta otwiera i kadruje jego obszary na mapie Aurum. Dystans do znanych spawnów tylko z aktualnych danych pozycji.
- Przesuwanie, zmiana rozmiaru, kłódka i zapis ustawień. Otwieranie z menu Aurum lub Ctrl+Shift+T.
- Oryginalna złoto-czarna ikona Aurum w 7 rozmiarach dla EXE, zasobnika, skrótów, instalatora i menu.
- 416 testów oraz kontrola przycisków WPF, ikony i podglądu 5 → 4 pety po osiągnięciu MAX. Szczegóły w PET-TRACKER.md.

# 0.2.5

- Aktualizacje w głównym menu okrągłej ikony Aurum, ze wskazaniem dostępnej wersji.
- Czystszy licznik DPS/HEAL: ze stopki usunięto aktualizacje, ikonę informacji i opis przechwytywania; usunięto napis PARTY / FORCE i etykietę solo.
- Ikona Aurum, podpowiedzi sprzętu/arkan i kompas są dostępne dla zrzutów ekranu.
- Odczyt arkan pomija własną podpowiedź, aby nie przesuwać jej i nie analizować własnych zaleceń.
- Poprawiono kasowanie potwierdzonego party/force podczas zmiany lokacji. Skład wraca po potwierdzeniu tej samej postaci i serwera, z nowymi ID aktorów.
- Zachowano odrzucanie obcych graczy, zmianę postaci i opuszczenie grupy. Nie dodano zgadywania składu z osób w pobliżu.
- 406 testów; regresja party/force po zmianie mapy odtworzona przez rzeczywisty przepływ resolvera. Test na żywo w party w Abyssie pozostaje do wykonania.

# 0.2.4

- Hidden Cube: wspólny stan pozycji, walidacja czasu/mapy i krótka predykcja wyłącznie z wiarygodnej pary pomiarów.
- Odrębne stany LIVE / SZACUNEK / NIEAKTUALNA POZYCJA; brak starego dystansu przedstawianego jako aktualny.
- Wykryta skrzynka pozostaje widoczna po utracie aktualności pozycji. Render co 33 ms niezależnie od odczytu kamery i pakietów.
- Osobna kontrola aktualności orientacji; usunięto dodatkowe opóźnienie animacji igły.
- Poprawiono kasowanie pozycji podczas obsługi tej samej ramki zmiany mapy.
- Diagnostyka obu kierunków PktMon, luk/duplikatów TCP, opóźnienia kolejki i źródeł pozycji.
- Ograniczenie: długi bieg bez nowych współrzędnych nie daje ciągłego dokładnego śledzenia. Nie dodano zgadywania niepotwierdzonych opcode'ów ani Ring-Fix. Szczegóły i testy w HIDDEN-CUBE-POSITION.md.

# 0.2.3

- Automatyczne wykrywanie własnej postaci po uruchomieniu Auruma w trakcie gry, bez oczekiwania wyłącznie na pakiet logowania.
- Potwierdzenie ID z bieżących komunikatów własnych statystyk; rozpoznawanie klasy z własnych umiejętności.
- Osobna pamięć nazw/serwerów/klas bez zapisywania starych ID jako bieżącej postaci.
- Wspólna identyfikacja dla DPS, podpowiedzi arkan/itemów, petów i pozycji.
- Komunikat synchronizacji, gdy gra jeszcze nie wysłała danych postaci; ochrona przed pomyleniem gracza z osobą obok.

# 0.2.2

- Osobne plany PvE DPS dla 8 klas: 104 plany slotów wyposażenia i 40 planów kart arkan.
- Własne statystyki, rodziny kart, kolejność skilli, bonusy zestawu i warunkowe alternatywy dla każdej klasy.
- Uzupełniono m.in. Inspiring Spell, Pummel / Punishment, Gale Arrow, Wish of Concentration i Mental Focus.
- Oddzielono główne cele obrażeń od dodatkowych celów leczenia i przeżywalności.
- Dodano opis wyborów i źródeł w BIS-RESEARCH.md oraz kontrolę legalnych skilli na kartach.
- Rozpoznawanie skilli arkan toleruje typowe pomyłki OCR (I/l/1, ł zamiast t/l, 0 zamiast o).
- Dopasowania dotyczą całych nazw i muszą być jednoznaczne; inne i ucięte nazwy nie są zgadywane.
- Niepotwierdzony odczyt nie jest przedstawiany jako pewny brak skilla na karcie.

# 0.2.1

- Naprawiono pomijanie DPS/HPS graczy w dungeonach, gdy ich tożsamość nie zawierała serwera.
- W instancji uwzględniani są jej nazwani uczestnicy, również po uruchomieniu licznika w trakcie dungeona.
- Poza dungeonem pozostaje filtrowanie własnego party/force; NPC i nierozpoznane efekty nie są graczami.
- Dodano diagnostykę kwalifikowania uczestników i testy restartu, leczenia, przywołań oraz wyjścia z instancji.

# 0.2.0

- Pierwszy instalator Windows x64 z aktualizacjami z GitHub Releases.
- Kanał stabilny i testowy; pobranie aktualizacji bez przerywania gry.
- Podmiana dopiero po kliknięciu „Uruchom ponownie”.
- Ustawienia, kolekcja petów i historia poza katalogiem wymienianym przy aktualizacji.
- Import danych ze starszej wersji przenośnej.
- Zachowane DPS/HEAL, mapa petów, Hidden Cube, liczniki dusz i wskazówki sprzętu/arkan.
- Obsługa uciętych nazw kart petów i arkan.

To pierwsze wydanie instalatora; nie ma jeszcze skonfigurowanego podpisu cyfrowego wydawcy.
