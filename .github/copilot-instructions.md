# Projekt: Rummilyzer
Silnik gry Rummikub w C# (aplikacja konsolowa, później interfejs w Unity).
Funkcje: stan gry, generowanie legalnych ruchów, ocena ruchów, boty, analiza partii.

## Struktura
- Rummilyzer.Core: cały silnik, BEZ Console.WriteLine i bez zależności od UI
- Rummilyzer.Console: tylko wejście/wyjście
- Rummilyzer.Tests: xUnit

## Zasady
- Core ma być zgodny z Unity: składnia maks. C# 9, bez `record struct`,
  bez `required`, bez file-scoped namespace (używaj `namespace X { }`).
- Płytki: 4 kolory x liczby 1-13, każda w 2 kopiach, plus 2 jokery (razem 106).
- Zestaw płytek trzymaj jako zliczenia `int[4, 13]` + licznik jokerów, nie jako List<Tile>.
- Pisz małe klasy z jedną odpowiedzialnością, nazwy po angielsku, komentarze po polsku.
- Do każdej nowej logiki dopisz testy xUnit.
- Nie zmieniaj plików ani nie dodawaj funkcji, o które nie poproszono.
- Nie dodawaj zewnętrznych pakietów NuGet bez pytania.# Projekt: Rummilyzer
Silnik gry Rummikub w C# (aplikacja konsolowa, później interfejs w Unity).
Funkcje: stan gry, generowanie legalnych ruchów, ocena ruchów, boty, analiza partii.

## Struktura
- Rummilyzer.Core: cały silnik, BEZ Console.WriteLine i bez zależności od UI
- Rummilyzer.Console: tylko wejście/wyjście
- Rummilyzer.Tests: xUnit

## Zasady
- Core ma być zgodny z Unity: składnia maks. C# 9, bez `record struct`,
  bez `required`, bez file-scoped namespace (używaj `namespace X { }`).
- Płytki: 4 kolory x liczby 1-13, każda w 2 kopiach, plus 2 jokery (razem 106).
- Zestaw płytek trzymaj jako zliczenia `int[4, 13]` + licznik jokerów, nie jako List<Tile>.
- Pisz małe klasy z jedną odpowiedzialnością, nazwy po angielsku, komentarze po polsku.
- Do każdej nowej logiki dopisz testy xUnit.
- Nie zmieniaj plików ani nie dodawaj funkcji, o które nie poproszono.
- Nie dodawaj zewnętrznych pakietów NuGet bez pytania.