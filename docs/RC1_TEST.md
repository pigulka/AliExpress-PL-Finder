# RC1 – wyłącznie testy / test only
Pakiet ma osobną tożsamość amlet3D.PLFinder.RC i certyfikat testowy. Nie jest aktualizacją Store ani pakietem do publikacji.
Dane: PLFinder_RC16, nie produkcyjne PLFinder i nie Alpha16. Nie przenosimy automatycznie danych.
Aby testować bez instalacji certyfikatu, użyj osobnego artefaktu EXE RC1.
Instalacja MSIX: zweryfikuj SHA256 i podpis, następnie na własnym komputerze testowym dodaj wyłącznie dołączony publiczny certyfikat do LocalMachine TrustedPeople (wymaga administratora). Nie dodawaj go do Trusted Root. Add-AppxPackage -Path .\amlet3D_PL_Finder_RC1_1.6.0.5_x64.msix. Po testach odinstaluj RC i usuń ten certyfikat z TrustedPeople. Nie zmieniaj zabezpieczeń organizacji. 
Test: uruchom RC i Store obok siebie, sprawdź PL/EN, Smart Search, 7 filtrów, sortowanie, motywy, historia, ulubione, restart, DPI. Do testu zgodności danych użyj kopii pliku V1.5 w izolowanym katalogu RC, przy zamkniętym RC. Nie edytuj oryginału.
Certyfikat generowany na potrzeby jednego buildu; klucz prywatny nie jest publikowany. Nie instaluj na komputerze produkcyjnym bez zgody administratora.
