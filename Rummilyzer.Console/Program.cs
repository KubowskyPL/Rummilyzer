using System.Diagnostics;
using System.Text;
using Rummilyzer.Core.Models;

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("Wpisz płytki jako liczba i kolor (R, B, K, O), np. 1R 2R 3R 5B.");
Console.WriteLine("Pusta linia oznacza pusty stół; wpisz q, aby zakończyć.");

while (true)
{
    Console.Write("Stół: ");
    string? tableText = Console.ReadLine();
    if (tableText == null || tableText.Trim().Equals("q", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    Console.Write("Stojak: ");
    string? rackText = Console.ReadLine();
    if (rackText == null || rackText.Trim().Equals("q", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    var stopwatch = new Stopwatch();
    try
    {
        TileCounts table = TileCountsTextConverter.Parse(tableText.ToUpperInvariant());
        TileCounts rack = TileCountsTextConverter.Parse(rackText.ToUpperInvariant());

        stopwatch.Start();
        MoveSolverResult result;
        try
        {
            result = MoveSolver.Solve(table, rack);
        }
        finally
        {
            stopwatch.Stop();
        }

        if (!result.IsPossible)
        {
            Console.WriteLine("Brak ruchu.");
        }
        else
        {
            Console.WriteLine($"Wyłożono ze stojaka: {result.TilesPlacedFromRack} płytek.");
            foreach (TileCounts layout in result.Layouts)
            {
                Console.WriteLine(TileCountsTextConverter.Format(layout));
            }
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
    finally
    {
        if (stopwatch.IsRunning)
        {
            stopwatch.Stop();
        }

        Console.WriteLine($"Czas obliczeń: {stopwatch.Elapsed.TotalMilliseconds:F2} ms");
    }
}
