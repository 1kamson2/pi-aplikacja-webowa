# Szyfrowanie obrazów

Aplikacja powstała w ramach projektu inżynierskiego. Pozwala zaszyfrować zdjęcie na komputerze i porównać efekt działania różnych metod szyfrowania.

| Oryginał | Po zaszyfrowaniu |
| :---: | :---: |
| ![Szary kot na białym tle](docs/screenshots/oryginal.jpeg) | ![To samo zdjęcie po zaszyfrowaniu wygląda jak kolorowy szum](docs/screenshots/wynik.jpeg) |
| ![Histogram zdjęcia z wyraźnym szczytem po prawej stronie](docs/screenshots/histogram-oryginal.jpeg) | ![Niemal płaski histogram zaszyfrowanego zdjęcia](docs/screenshots/histogram-wynik.jpeg) |

Na wykresie pod zdjęciem kota widać wysoki szczyt po prawej stronie. Odpowiada za niego białe tło. Po zaszyfrowaniu odcienie występują niemal równie często, więc wykres jest prawie płaski.

## Jak zaszyfrować zdjęcie?

1. Przeciągnij zdjęcie do okna aplikacji lub kliknij **wybierz plik**.
2. W zakładce **Algorytmy** wybierz metodę szyfrowania i kliknij **Przetwórz obraz**.
3. Przełączaj się między widokami **Oryginał** i **Wynik**. Aby zapisać zaszyfrowane zdjęcie, kliknij **Zapisz obraz**.

Po ponownym otwarciu aplikacji w zakładce **Historia** znajdziesz obie wersje zdjęcia. Kliknij miniaturę, żeby ją powiększyć. W zakładce **Histogramy** możesz tak samo przeglądać wykresy.
