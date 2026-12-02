using System;
using System.Text.RegularExpressions;
using Rummilyzer.Core.Models;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("Polecenia: stojak <płytki>, stol \"<układ>\" \"<układ>\", najlepszy, q");
Console.WriteLine("Płytki zapisuj jako liczba i kolor R, B, K lub O, np. 1R 2R 3R 5B.");

var table = new Table();
var rack = new Rack();
while (true)
{
    Console.Write("> ");
    string? commandLine = Console.ReadLine();
    if (commandLine == null || commandLine.Trim().Equals("q", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    string trimmed = commandLine.Trim();
    int separator = trimmed.IndexOf(' ');
    string command = separator < 0 ? trimmed : trimmed.Substring(0, separator);
    string arguments = separator < 0 ? string.Empty : trimmed.Substring(separator + 1).Trim();

    try
    {
        if (command.Equals("stojak", StringComparison.OrdinalIgnoreCase))
        {
            TileCounts parsedRack = TileCountsTextConverter.Parse(arguments.ToUpperInvariant());
            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    var tile = new Tile((TileColor)color, number);
                    int currentAmount = rack.Tiles.Get(tile);
                    if (currentAmount > 0)
                    {
                        rack.Tiles.Remove(tile, currentAmount);
                    }

                    int parsedAmount = parsedRack.Get(tile);
                    if (parsedAmount > 0)
                    {
                        rack.Tiles.Add(tile, parsedAmount);
                    }
                }
            }

            var joker = new Tile(TileColor.Red, 0, true);
            if (rack.Tiles.JokerCount > 0)
            {
                rack.Tiles.Remove(joker, rack.Tiles.JokerCount);
            }

            if (parsedRack.JokerCount > 0)
            {
                rack.Tiles.Add(joker, parsedRack.JokerCount);
            }

            Console.WriteLine("Zaktualizowano stojak.");
        }
        else if (command.Equals("stol", StringComparison.OrdinalIgnoreCase))
        {
            var layouts = new System.Collections.Generic.List<TileCounts>();
            MatchCollection matches = Regex.Matches(arguments, "\\\"([^\\\"]*)\\\"");
            if (matches.Count == 0 && arguments.Length > 0)
            {
                throw new FormatException("Układy stołu należy podać w cudzysłowach.");
            }

            foreach (Match match in matches)
            {
                layouts.Add(TileCountsTextConverter.Parse(match.Groups[1].Value.ToUpperInvariant()));
            }

            table.ReplaceLayouts(layouts);
            Console.WriteLine("Zaktualizowano stół.");
        }
        else if (command.Equals("najlepszy", StringComparison.OrdinalIgnoreCase) && arguments.Length == 0)
        {
            var moves = MoveEvaluator.GetBestMoves(table.GetTileCounts(), rack.Tiles, false, 5);
            if (moves.Count == 0)
            {
                Console.WriteLine("Brak ruchu.");
            }
            else
            {
                for (int index = 0; index < moves.Count; index++)
                {
                    Move move = moves[index];
                    Console.WriteLine($"{index + 1}. Ocena {move.Score}; wyłożono {move.TilesPlayed} płytek ({move.PointsPlayed} pkt):");
                    foreach (TileCounts layout in move.Layouts)
                    {
                        Console.WriteLine("   " + TileCountsTextConverter.Format(layout));
                    }
                }
            }
        }
        else
        {
            Console.WriteLine("Nieznane polecenie.");
        }
    }
    catch (FormatException exception)
    {
        Console.WriteLine($"Błędny zapis płytek: {exception.Message}");
    }
    catch (NotSupportedException exception)
    {
        Console.WriteLine($"Jeszcze nieobsługiwane: {exception.Message}");
    }
}
