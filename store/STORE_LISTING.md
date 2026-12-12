# Microsoft Store — materiały zgłoszeniowe

Nazwa: amlet3D PL Finder
Kategoria proponowana: Narzędzia i programy użytkowe
Cena: bezpłatna
Język aplikacji: polski

## Opis
Kompaktowe narzędzie Windows ułatwiające wyszukiwanie produktów na AliExpress z wybranym krajem magazynu. Wpisz frazę, wybierz kraj lub Unię Europejską i otwórz wyniki w domyślnej przeglądarce. Rozwiń dodatkowe filtry: Szybko i za darmo, Choice, Darmowa dostawa, Zniżka i Supercena. Sortuj według ceny lub liczby zamówień. Zachowuj ulubione zapytania, wracaj do 50 ostatnich wyszukiwań i przypnij okno nad innymi aplikacjami.

Aplikacja nie wymaga konta ani uprawnień administratora. Historia, ulubione i ostatnie ustawienia filtrów zapisywane są lokalnie. AliExpress może ignorować filtry; rzeczywisty kraj wysyłki należy sprawdzić w ofercie. Narzędzie jest niezależne i nie jest oficjalną aplikacją AliExpress.

## Co nowego w wersji 1.5
- Wysyłka z Unii Europejskiej i rozszerzona lista krajów.
- Rozwijany panel pięciu dodatkowych filtrów oraz licznik aktywnych filtrów.
- Sortowanie według ceny i liczby zamówień.
- Zapamiętywanie ostatnich ustawień oraz filtrów w historii i ulubionych.
- Resetowanie filtrów.

## Uzasadnienie runFullTrust (dla certyfikacji)
The app is a conventional .NET Framework Windows Forms desktop application. It needs full-trust desktop execution for its WinForms window, always-on-top behavior, local JSON file storage and opening HTTPS search links in the user's default browser. It runs as a standard user and does not request elevation, install drivers or services, or execute downloaded code.

## Testy dla recenzenta
1. Uruchom aplikację bez konta.
2. Wpisz ESP32, wybierz Polska i kliknij Szukaj na AliExpress.
3. Sprawdź otwarcie domyślnej przeglądarki.
4. Zapisz frazę w ulubionych; sprawdź historię i wczytanie wpisu.
5. Zamknij i uruchom ponownie; sprawdź trwałość danych.
6. Wyłącz i włącz opcję Na wierzchu.
7. Usuń wpis z historii lub ulubionych.
8. Wybierz UE, rozwiń filtry, zaznacz Choice i Darmowa dostawa, wybierz cenę rosnąco; sprawdź adres HTTPS i aktywne filtry w przeglądarce.
9. Zamknij i uruchom aplikację ponownie; sprawdź przywrócenie ustawień i licznik filtrów.

Uwaga: aplikacja wymaga internetu jedynie do wyświetlenia wyników w przeglądarce. Nie gwarantuje prawidłowego filtrowania po stronie AliExpress.

## Certification notes (English)
Update to the existing Store app. No new privileges or external services. Test EU warehouse, combined filters and price sorting in the default browser; save and restore favorites and history; restart to verify local preferences. AliExpress controls actual filtering and may ignore parameters.
