# Microsoft Store — materiały zgłoszeniowe

Nazwa: amlet3D PL Finder
Kategoria proponowana: Narzędzia i programy użytkowe
Cena: bezpłatna
Język aplikacji: polski

## Opis
Kompaktowe narzędzie Windows ułatwiające wyszukiwanie produktów na AliExpress z wybranym krajem magazynu. Wpisz frazę, wybierz kraj i otwórz wyniki w domyślnej przeglądarce. Zachowuj ulubione zapytania, wracaj do 50 ostatnich wyszukiwań i przypnij okno nad innymi aplikacjami.

Aplikacja nie wymaga konta ani uprawnień administratora. Historia i ulubione zapisywane są lokalnie. AliExpress może ignorować filtr magazynu; rzeczywisty kraj wysyłki należy sprawdzić w ofercie. Narzędzie jest niezależne i nie jest oficjalną aplikacją AliExpress.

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

Uwaga: aplikacja wymaga internetu jedynie do wyświetlenia wyników w przeglądarce. Nie gwarantuje prawidłowego filtrowania po stronie AliExpress.
