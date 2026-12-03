using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Rummilyzer.Core.Models;

namespace Rummilyzer.ConsoleApp
{
    internal static class ConsoleMenu
    {
        private const int DisplayedMoveCount = 5;
        private const int MonteCarloSimulationCount = 12;
        private const int MaximumSimulationTurns = 5000;
        private static GameHistory? _lastHistory;
        private static string _historyDirectory = Environment.CurrentDirectory;
        private static BotDifficulty _selectedDifficulty = BotDifficulty.Random;
        private static bool _quitRequested;

        public static void Run()
        {
            System.Console.OutputEncoding = System.Text.Encoding.UTF8;
            var table = new Table();
            var rack = new Rack();
            bool firstLay = false;
            bool needsCommandSeparator = false;

            PrintHelp();
            while (true)
            {
                if (_quitRequested)
                {
                    return;
                }

                if (needsCommandSeparator)
                {
                    System.Console.WriteLine();
                    needsCommandSeparator = false;
                }

                System.Console.Write("> ");
                string? commandLine = System.Console.ReadLine();
                if (commandLine == null)
                {
                    return;
                }

                string[] parts = SplitCommand(commandLine);
                if (parts.Length == 0)
                {
                    continue;
                }

                needsCommandSeparator = true;

                string command = parts[0].ToLowerInvariant();
                try
                {
                    if (command == "q" || command == "quit")
                    {
                        return;
                    }

                    switch (command)
                    {
                        case "pomoc":
                        case "help":
                            PrintHelp();
                            break;
                        case "stojak":
                        case "rack":
                            SetRack(rack, string.Join(" ", parts, 1, parts.Length - 1));
                            System.Console.Write("Rack: ");
                            PrintTileCounts(TileCountsTextConverter.Format(rack.Tiles));
                            System.Console.WriteLine();
                                break;
                            case "stol":
                        case "table":
                            int tableSeparator = commandLine.IndexOf(' ');
                            SetTable(table, tableSeparator < 0 ? string.Empty : commandLine.Substring(tableSeparator + 1));
                            PrintTable(table.Layouts);
                            break;
                        case "pierwsze":
                        case "thirty":
                            firstLay = ParseFirstLay(parts);
                            System.Console.WriteLine("Thirty-point opening rule: " + (firstLay ? "on" : "off"));
                            break;
                        case "najlepszy":
                        case "best":
                            int maximumMoves = parts.Length > 1 ? ParsePositiveOrZero(parts[1], "limit") : DisplayedMoveCount;
                            List<Move> bestMoves = GetMoves(table, rack, firstLay, maximumMoves, out TimeSpan calculationTime);
                            PrintMoves(bestMoves, calculationTime);
                            break;
                        case "analizuj":
                        case "analyze":
                            AnalyzeCandidate(table, rack, firstLay, ParseRequiredInteger(parts, 1, "move number"));
                            break;
                        case "trening":
                        case "practice":
                            RunTraining(table, rack, firstLay);
                            break;
                        case "co":
                            _selectedDifficulty = ParseDifficulty(parts, 1);
                            if (parts.Length != 2)
                            {
                                throw new ArgumentException("Usage: co easy|pro");
                            }

                            System.Console.WriteLine("Selected bot: " + DifficultyName(_selectedDifficulty));
                            break;
                        case "gra":
                        case "play":
                            BotDifficulty difficulty = parts.Length > 1 ? ParseDifficulty(parts, 1) : _selectedDifficulty;
                            RunHumanGame(difficulty, Environment.TickCount);
                            break;
                        case "boty":
                            RunBotGame(ParseDifficulty(parts, 1), ParseDifficulty(parts, 2), Environment.TickCount);
                            break;
                        case "symuluj":
                        case "simulate":
                            RunSimulations(parts);
                            break;
                        case "jsonpath":
                            SetHistoryDirectory(parts);
                            break;
                        case "zapisz":
                        case "save":
                            SaveHistory(parts);
                            break;
                        case "odtworz":
                        case "replay":
                            ReplayHistory(parts);
                            break;
                        default:
                            System.Console.WriteLine("Unknown command. Type 'help' to see available commands.");
                            break;
                    }
                }
                catch (ArgumentException exception)
                {
                    System.Console.WriteLine("Invalid input: " + exception.Message);
                }
                catch (FormatException exception)
                {
                    System.Console.WriteLine("Invalid format: " + exception.Message);
                }
                catch (InvalidOperationException exception)
                {
                    System.Console.WriteLine("Operation failed: " + exception.Message);
                }
                catch (IOException exception)
                {
                    System.Console.WriteLine("File error: " + exception.Message);
                }
                catch (JsonException exception)
                {
                    System.Console.WriteLine("Invalid history file: " + exception.Message);
                }
            }
        }

        private static void PrintHelp()
        {
            System.Console.WriteLine("Rummilyzer — manual testing commands");
            System.Console.WriteLine("  help                              list commands");
            System.Console.WriteLine("  rack <tiles>                      set your rack; colors R/B/K/O, joker J");
            System.Console.WriteLine("  table \"1R 2R 3R\" [...]            set table layouts; table without arguments clears table");
            System.Console.WriteLine("  thirty on|off                     enable or disable the 30-point opening rule");
            System.Console.WriteLine("  best [limit]                      generate and rank legal moves");
            System.Console.WriteLine("  analyze <number>                  analyze a move from the best-moves list");
            System.Console.WriteLine("  practice                          enter training mode");
            System.Console.WriteLine("  co easy|pro                       select the bot difficulty (easy by default)");
            System.Console.WriteLine("  play [easy|pro]                   play against the selected bot; optional one-game override");
            System.Console.WriteLine("  simulate <games> [bot 1] [bot 2]  compare bots (easy|pro; default: easy vs pro)");
            System.Console.WriteLine("  jsonpath <folder>                 set or show the folder for game history files");
            System.Console.WriteLine("  save <name>                       save the last game's history as a .json file");
            System.Console.WriteLine("  replay <name.json>                replay a history from the selected folder");
            System.Console.WriteLine("  quit                              exit the application");
            System.Console.WriteLine("A combination is either same-number tiles in different colors or consecutive tiles in one color.");
            System.Console.WriteLine("Each suggested move shows the complete table after that move, split into combinations.");
            System.Console.WriteLine("In play: move <number>, best, analyze <number>, draw, save <name>, quit");
            System.Console.WriteLine("In replay: next, back, seek <turn>, quit");
            System.Console.WriteLine("Quick example:");
            System.Console.WriteLine("  rack 7R 10B");
            System.Console.WriteLine("  table \"4R 5R 6R\"");
            System.Console.WriteLine("  best");
        }

        private static string[] SplitCommand(string commandLine)
        {
            MatchCollection matches = Regex.Matches(commandLine, "\\\"([^\\\"]*)\\\"|([^\\s]+)");
            var parts = new List<string>(matches.Count);
            foreach (Match match in matches)
            {
                parts.Add(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
            }

            return parts.ToArray();
        }

        private static void SetRack(Rack rack, string text)
        {
            TileCounts parsed = TileCountsTextConverter.Parse(text.ToUpperInvariant());
            if (parsed.Total() > 14)
            {
                throw new ArgumentException("A rack cannot contain more than 14 tiles.");
            }

            if (parsed.JokerCount > 2)
            {
                throw new ArgumentException("A rack cannot contain more than two jokers.");
            }

            for (int color = 0; color < 4; color++)
            {
                for (int number = 1; number <= 13; number++)
                {
                    if (parsed.Get((TileColor)color, number) > 2)
                    {
                        throw new ArgumentException("A rack cannot contain more than two copies of the same tile.");
                    }

                    int currentAmount = rack.Tiles.Get((TileColor)color, number);
                    if (currentAmount > 0)
                    {
                        rack.Tiles.Remove(new Tile((TileColor)color, number), currentAmount);
                    }

                    int parsedAmount = parsed.Get((TileColor)color, number);
                    if (parsedAmount > 0)
                    {
                        rack.Tiles.Add(new Tile((TileColor)color, number), parsedAmount);
                    }
                }
            }

            if (rack.Tiles.JokerCount > 0)
            {
                rack.Tiles.Remove(new Tile(TileColor.Red, 0, true), rack.Tiles.JokerCount);
            }

            if (parsed.JokerCount > 0)
            {
                rack.Tiles.Add(new Tile(TileColor.Red, 0, true), parsed.JokerCount);
            }
        }

        private static void SetTable(Table table, string commandArguments)
        {
            MatchCollection matches = Regex.Matches(commandArguments, "\\\"([^\\\"]*)\\\"");
            string remainder = Regex.Replace(commandArguments, "\\\"([^\\\"]*)\\\"", string.Empty).Trim();
            if (remainder.Length > 0)
            {
                throw new FormatException("Table layouts must be enclosed in quotation marks.");
            }

            var layouts = new List<TileCounts>(matches.Count);
            foreach (Match match in matches)
            {
                layouts.Add(TileCountsTextConverter.Parse(match.Groups[1].Value.ToUpperInvariant()));
            }

            table.ReplaceLayouts(layouts);
        }

        private static bool ParseFirstLay(string[] parts)
        {
            if (parts.Length != 2)
            {
                throw new ArgumentException("Usage: thirty on|off");
            }

            if (parts[1].Equals("on", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (parts[1].Equals("off", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            throw new ArgumentException("Value must be on or off.");
        }

        private static int ParsePositiveOrZero(string value, string name)
        {
            int parsed;
            if (!int.TryParse(value, out parsed) || parsed < 0)
            {
                throw new ArgumentException("Invalid value for " + name + ".");
            }

            return parsed;
        }

        private static int ParseRequiredInteger(string[] parts, int index, string name)
        {
            if (parts.Length <= index)
            {
                throw new ArgumentException("Missing value for " + name + ".");
            }

            return ParsePositiveOrZero(parts[index], name);
        }

        private static BotDifficulty ParseDifficulty(string[] parts, int index)
        {
            if (parts.Length <= index)
            {
                return BotDifficulty.Random;
            }

            string value = parts[index].ToLowerInvariant();
            if (value == "easy" || value == "losowy" || value == "random")
            {
                return BotDifficulty.Random;
            }

            if (value == "pro" || value == "montecarlo" || value == "monte-carlo")
            {
                return BotDifficulty.MonteCarlo;
            }

            if (value == "zachlanny" || value == "greedy")
            {
                return BotDifficulty.Greedy;
            }

            throw new ArgumentException("Bot level must be easy or pro.");
        }

        private static string DifficultyName(BotDifficulty difficulty)
        {
            return difficulty == BotDifficulty.MonteCarlo ? "pro" : difficulty == BotDifficulty.Random ? "easy" : "greedy";
        }

        private static List<Move> GetMoves(Table table, Rack rack, bool firstLay, int maximumMoves)
        {
            TimeSpan ignoredCalculationTime;
            return GetMoves(table, rack, firstLay, maximumMoves, out ignoredCalculationTime);
        }

        private static List<Move> GetMoves(Table table, Rack rack, bool firstLay, int maximumMoves, out TimeSpan calculationTime)
        {
            var stopwatch = Stopwatch.StartNew();
            TileCounts tableTiles = firstLay ? new TileCounts() : table.GetTileCounts();
            List<Move> moves = MoveEvaluator.GetBestMoves(tableTiles, rack.Tiles, firstLay, maximumMoves);
            stopwatch.Stop();
            calculationTime = stopwatch.Elapsed;
            return moves;
        }

        private static void PrintMoves(IReadOnlyList<Move> moves, TimeSpan calculationTime)
        {
            System.Console.WriteLine("Move search completed in " + calculationTime.TotalMilliseconds.ToString("F2") + " ms.");
            if (moves.Count == 0)
            {
                System.Console.WriteLine("No legal moves found.");
                return;
            }

            for (int index = 0; index < moves.Count; index++)
            {
                PrintMove(index + 1, moves[index], calculationTime);
            }
        }

        private static void PrintMove(int index, Move move, TimeSpan calculationTime)
        {
            System.Console.WriteLine("Move " + index + " | tiles played: " + move.TilesPlayed + " | calculation: " + calculationTime.TotalMilliseconds.ToString("F2") + " ms");
            System.Console.Write("Score " + move.Score + " (" + move.PointsPlayed + " points); from your rack: ");
            PrintTileCounts(TileCountsTextConverter.Format(move.TilesFromRack));
            System.Console.WriteLine();
            System.Console.WriteLine("Complete table after this move:");
            PrintLayouts(move.Layouts);
        }

        private static void PrintLayouts(IReadOnlyList<TileCounts> layouts)
        {
            for (int index = 0; index < layouts.Count; index++)
            {
                TileCounts layout = layouts[index];
                bool isRun = layout.IsValidRun();
                bool isGroup = layout.IsValidGroup();
                string combinationType = isRun ? "run" : isGroup ? "group" : layout.JokerCount > 0 ? "includes joker" : "invalid combination";
                if (layout.JokerCount > 0 && (isRun || isGroup))
                {
                    combinationType += " with joker";
                }

                System.Console.Write("Combination " + (index + 1) + " (" + combinationType + "): ");
                bool hasPrintedTile = false;

                try
                {
                    for (int color = 0; color < 4; color++)
                    {
                        for (int number = 1; number <= 13; number++)
                        {
                            int count = layout.Get((TileColor)color, number);
                            for (int copy = 0; copy < count; copy++)
                            {
                                PrintTile(new Tile((TileColor)color, number), hasPrintedTile);
                                hasPrintedTile = true;
                            }
                        }
                    }

                    for (int joker = 0; joker < layout.JokerCount; joker++)
                    {
                        PrintTile(new Tile(TileColor.Red, 0, true), hasPrintedTile);
                        hasPrintedTile = true;
                    }
                }
                finally
                {
                    System.Console.ResetColor();
                }

                System.Console.WriteLine();
            }
        }

        private static void PrintTile(Tile tile, bool prependSpace)
        {
            try
            {
                System.Console.ForegroundColor = GetTileColor(tile);
                if (prependSpace)
                {
                    System.Console.Write(" ");
                }

                System.Console.Write(tile.ToString());
            }
            finally
            {
                System.Console.ResetColor();
            }
        }

        private static ConsoleColor GetTileColor(Tile tile)
        {
            if (tile.IsJoker)
            {
                return ConsoleColor.Magenta;
            }

            switch (tile.Color)
            {
                case TileColor.Red:
                    return ConsoleColor.Red;
                case TileColor.Blue:
                    return ConsoleColor.DarkCyan;
                case TileColor.Black:
                    return ConsoleColor.White;
                case TileColor.Orange:
                    return ConsoleColor.DarkYellow;
                default:
                    return ConsoleColor.Gray;
            }
        }

        private static void PrintTileCounts(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                System.Console.Write("none");
                return;
            }

            TileCounts tiles = TileCountsTextConverter.Parse(text);
            bool hasPrintedTile = false;
            try
            {
                for (int color = 0; color < 4; color++)
                {
                    for (int number = 1; number <= 13; number++)
                    {
                        int count = tiles.Get((TileColor)color, number);
                        for (int copy = 0; copy < count; copy++)
                        {
                            PrintTile(new Tile((TileColor)color, number), hasPrintedTile);
                            hasPrintedTile = true;
                        }
                    }
                }

                for (int joker = 0; joker < tiles.JokerCount; joker++)
                {
                    PrintTile(new Tile(TileColor.Red, 0, true), hasPrintedTile);
                    hasPrintedTile = true;
                }
            }
            finally
            {
                System.Console.ResetColor();
            }
        }

        private static void AnalyzeCandidate(Table table, Rack rack, bool firstLay, int candidateNumber)
        {
            var stopwatch = Stopwatch.StartNew();
            List<Move> moves = GetMoves(table, rack, firstLay, DisplayedMoveCount);
            if (candidateNumber < 1 || candidateNumber > moves.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(candidateNumber), "Move number is outside the list. Run 'best' first.");
            }

            MoveAnalysisResult result = MoveAnalyzer.Analyze(firstLay ? new TileCounts() : table.GetTileCounts(), rack.Tiles, moves[candidateNumber - 1], firstLay);
            stopwatch.Stop();
            PrintAnalysis(result, stopwatch.Elapsed);
        }

        private static void PrintAnalysis(MoveAnalysisResult result, TimeSpan calculationTime)
        {
            PrintMove(1, result.PlayedMove, calculationTime);
            System.Console.WriteLine(result.IsOptimal
                ? "This move is among the best available options."
                : "A higher-scoring move was available.");
            System.Console.WriteLine("Move score: " + result.PlayedScore + "; best score: " + result.BestScore + "; rank: " + result.Rank);
            System.Console.WriteLine("Higher-scoring moves: " + result.BetterMoves.Count);
        }

        private static void RunTraining(Table table, Rack rack, bool firstLay)
        {
            var session = new TrainingSession(firstLay ? new TileCounts() : table.GetTileCounts(), rack.Tiles, firstLay);
            List<Move> moves = GetMoves(table, rack, firstLay, DisplayedMoveCount, out TimeSpan calculationTime);
            if (moves.Count == 0)
            {
                System.Console.WriteLine("No legal moves to practice. Set your rack and table with 'rack' and 'table'.");
                return;
            }

            System.Console.WriteLine("Choose a move number to analyze; type quit to exit the application or q to return to the menu.");
            PrintMoves(moves, calculationTime);
            while (true)
            {
                System.Console.Write("practice> ");
                string? input = System.Console.ReadLine();
                if (input == null || input.Trim().Equals("q", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (input.Trim().Equals("quit", StringComparison.OrdinalIgnoreCase))
                {
                    _quitRequested = true;
                    return;
                }

                int candidateNumber;
                if (!int.TryParse(input, out candidateNumber) || candidateNumber < 1 || candidateNumber > moves.Count)
                {
                    System.Console.WriteLine("Enter a listed move number, q to return, or quit to exit.");
                    continue;
                }

                var stopwatch = Stopwatch.StartNew();
                MoveAnalysisResult result = session.SubmitMove(moves[candidateNumber - 1]);
                stopwatch.Stop();
                System.Console.WriteLine("Attempt " + session.Attempts + ".");
                PrintAnalysis(result, stopwatch.Elapsed);
            }
        }

        private static void RunHumanGame(BotDifficulty difficulty, int seed)
        {
            var game = new GameState(2, new Random(seed));
            _lastHistory = game.History;
            var bot = CreateBot(difficulty, seed + 1);
            System.Console.WriteLine("Game started: you versus " + DifficultyName(difficulty) + " bot.");
            System.Console.WriteLine("Turn commands: move <number>, best, analyze <number>, draw, save <name>, q (menu), quit (exit).");

            while (!game.IsFinished)
            {
                if (game.CurrentPlayerIndex != 0)
                {
                    System.Console.WriteLine();
                    System.Console.WriteLine("============================================================");
                    System.Console.WriteLine("BOT TURN  |  " + DifficultyName(difficulty));
                    System.Console.WriteLine("------------------------------------------------------------");
                    int historyCount = game.History.Turns.Count;
                    bot.PlayTurn(game);
                    PrintBotTurn(game.History.Turns[historyCount]);
                    continue;
                }

                System.Console.WriteLine();
                System.Console.WriteLine("============================================================");
                System.Console.WriteLine("YOUR TURN  |  Bag: " + game.Bag.Total());
                System.Console.WriteLine("------------------------------------------------------------");
                System.Console.Write("Your rack: ");
                PrintTileCounts(TileCountsTextConverter.Format(game.PlayerRacks[0].Tiles));
                System.Console.WriteLine();
                PrintTable(game.Table.Layouts);
                var stopwatch = Stopwatch.StartNew();
                List<Move> moves = game.GetBestMoves(DisplayedMoveCount);
                stopwatch.Stop();
                PrintMoves(moves, stopwatch.Elapsed);
                if (moves.Count == 0)
                {
                    System.Console.WriteLine("You can draw a tile.");
                }

                System.Console.Write("play> ");
                string? input = System.Console.ReadLine();
                if (input == null || input.Trim().Equals("q", StringComparison.OrdinalIgnoreCase))
                {
                    System.Console.WriteLine("Game paused. Return to the main menu to save its history.");
                    return;
                }

                if (input.Trim().Equals("quit", StringComparison.OrdinalIgnoreCase))
                {
                    _quitRequested = true;
                    return;
                }

                string[] parts = SplitCommand(input);
                if (parts.Length == 0)
                {
                    continue;
                }

                try
                {
                    string command = parts[0].ToLowerInvariant();
                    if (command == "ruch" || command == "move")
                    {
                        int number = ParseRequiredInteger(parts, 1, "move number");
                        if (number < 1 || number > moves.Count)
                        {
                            throw new ArgumentOutOfRangeException(nameof(number), "Move number is outside the list.");
                        }

                        game.ApplyMove(moves[number - 1]);
                        System.Console.WriteLine("You played move " + number + ".");
                        System.Console.WriteLine();
                    }
                    else if (command == "dobierz" || command == "draw")
                    {
                        game.PassOrDraw();
                        System.Console.WriteLine("You drew a tile.");
                        System.Console.WriteLine();
                    }
                    else if (command == "najlepszy" || command == "best")
                    {
                        PrintMoves(moves, stopwatch.Elapsed);
                    }
                    else if (command == "analiza" || command == "analyze")
                    {
                        int number = ParseRequiredInteger(parts, 1, "move number");
                        if (number < 1 || number > moves.Count)
                        {
                            throw new ArgumentOutOfRangeException(nameof(number), "Move number is outside the list.");
                        }

                        var analysisStopwatch = Stopwatch.StartNew();
                        MoveAnalysisResult analysis = game.AnalyzeMove(moves[number - 1]);
                        analysisStopwatch.Stop();
                        PrintAnalysis(analysis, analysisStopwatch.Elapsed);
                    }
                    else if (command == "zapisz" || command == "save")
                    {
                        SaveHistory(parts, game.History);
                    }
                    else if (command == "pomoc" || command == "help")
                    {
                        System.Console.WriteLine("Use move <number>, best, analyze <number>, draw, save <name>, q, or quit.");
                    }
                    else
                    {
                        System.Console.WriteLine("Unknown command. Type 'help'.");
                    }
                }
                catch (ArgumentException exception)
                {
                    System.Console.WriteLine("Invalid input: " + exception.Message);
                }
                catch (InvalidOperationException exception)
                {
                    System.Console.WriteLine("Move failed: " + exception.Message);
                }
                catch (IOException exception)
                {
                    System.Console.WriteLine("File error: " + exception.Message);
                }
            }

            System.Console.WriteLine(game.WinnerPlayerIndex.HasValue
                ? "Game over. Player " + (game.WinnerPlayerIndex.Value + 1) + " wins."
                : "Game over — draw, the bag is empty.");
            System.Console.WriteLine("Save the history from the main menu with 'save <name>'.");
        }

        private static void RunBotGame(BotDifficulty firstDifficulty, BotDifficulty secondDifficulty, int seed)
        {
            var game = new GameState(2, new Random(seed));
            _lastHistory = game.History;
            System.Console.WriteLine("Starting " + DifficultyName(firstDifficulty) + " vs " + DifficultyName(secondDifficulty) + " game (" + MaximumSimulationTurns + " turn limit).");
            var bots = new[] { CreateBot(firstDifficulty, seed + 1), CreateBot(secondDifficulty, seed + 2) };
            int turns = new SimpleBot().PlayGame(game, bots, MaximumSimulationTurns);
            PrintGameResult(game, turns);
            System.Console.WriteLine("Save the last game's history with 'save <name>'.");
        }

        private static void RunSimulations(string[] parts)
        {
            int count = ParseRequiredInteger(parts, 1, "number of games");
            if (count < 1 || count > 1000)
            {
                throw new ArgumentOutOfRangeException(nameof(count), "The number of games must be between 1 and 1000.");
            }

            BotDifficulty firstDifficulty = parts.Length > 2 ? ParseDifficulty(parts, 2) : BotDifficulty.Random;
            BotDifficulty secondDifficulty = parts.Length > 3 ? ParseDifficulty(parts, 3) : BotDifficulty.MonteCarlo;
            int firstWins = 0;
            int secondWins = 0;
            int draws = 0;
            int cappedGames = 0;
            int totalTurns = 0;
            int seed = Environment.TickCount;

            for (int gameIndex = 0; gameIndex < count; gameIndex++)
            {
                System.Console.WriteLine("Game " + (gameIndex + 1) + "/" + count + " — " + DifficultyName(firstDifficulty) + " vs " + DifficultyName(secondDifficulty) + ".");
                var game = new GameState(2, new Random(seed + gameIndex));
                _lastHistory = game.History;
                var bots = new[]
                {
                    CreateBot(firstDifficulty, seed + gameIndex * 2 + 1),
                    CreateBot(secondDifficulty, seed + gameIndex * 2 + 2)
                };
                int turns = new SimpleBot().PlayGame(game, bots, MaximumSimulationTurns);
                totalTurns += turns;
                if (!game.IsFinished)
                {
                    cappedGames++;
                }
                else if (game.WinnerPlayerIndex == 0)
                {
                    firstWins++;
                }
                else if (game.WinnerPlayerIndex == 1)
                {
                    secondWins++;
                }
                else
                {
                    draws++;
                }
            }

            System.Console.WriteLine("Results: " + count + " games; Player 1 (" + DifficultyName(firstDifficulty) + ") wins: " + firstWins + "; Player 2 (" + DifficultyName(secondDifficulty) + ") wins: " + secondWins + "; draws: " + draws + "; turn limit reached: " + cappedGames + ".");
            System.Console.WriteLine("Average turns per game: " + (totalTurns / (double)count).ToString("F1"));
        }

        private static SimpleBot CreateBot(BotDifficulty difficulty, int seed)
        {
            return new SimpleBot(difficulty, new Random(seed), MonteCarloSimulationCount);
        }

        private static void PrintGameResult(GameState game, int turns)
        {
            System.Console.WriteLine("Turns played: " + turns + (game.IsFinished ? string.Empty : " (turn limit reached)"));
            System.Console.WriteLine(game.WinnerPlayerIndex.HasValue
                ? "Player " + (game.WinnerPlayerIndex.Value + 1) + " wins."
                : game.IsFinished ? "Draw — the bag is empty." : "The game did not finish.");
            System.Console.WriteLine("Tiles left in bag: " + game.Bag.Total() + "; recorded turns: " + game.History.Turns.Count);
        }

        private static void PrintBotTurn(GameHistoryTurn turn)
        {
            string action = string.IsNullOrEmpty(turn.Action) ? "move" : turn.Action;
            string tilesPlayed = turn.TilesPlayed ?? string.Empty;
            string tilesDrawn = turn.TilesDrawn ?? string.Empty;
            System.Console.Write("Action: " + action);
            if (tilesPlayed.Length > 0)
            {
                System.Console.Write(" — played: ");
                PrintTileCounts(tilesPlayed);
            }

            if (tilesDrawn.Length > 0)
            {
                System.Console.Write(" — drew: ");
                PrintTileCounts(tilesDrawn);
            }

            System.Console.WriteLine();
            System.Console.WriteLine("------------------------------------------------------------");
            System.Console.WriteLine();
        }

        private static void SetHistoryDirectory(string[] parts)
        {
            if (parts.Length == 1)
            {
                System.Console.WriteLine("History folder: " + _historyDirectory);
                return;
            }

            string directory = string.Join(" ", parts, 1, parts.Length - 1).Trim();
            if (directory.Length == 0 || !Directory.Exists(directory))
            {
                throw new DirectoryNotFoundException("The selected history folder does not exist: " + directory);
            }

            _historyDirectory = Path.GetFullPath(directory);
            System.Console.WriteLine("History folder set to: " + _historyDirectory);
        }

        private static void SaveHistory(string[] parts, GameHistory? history = null)
        {
            if (parts.Length < 2)
            {
                throw new ArgumentException("Usage: save <name>");
            }

            GameHistory? historyToSave = history ?? _lastHistory;
            if (historyToSave == null)
            {
                throw new InvalidOperationException("There is no game history to save. Start a game with 'play' or 'simulate' first.");
            }

            string fileName = string.Join(" ", parts, 1, parts.Length - 1).Trim();
            if (fileName.Length == 0 || !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal))
            {
                throw new ArgumentException("Enter a file name only; use 'jsonpath' to choose the folder.");
            }

            string extension = Path.GetExtension(fileName);
            if (extension.Length == 0)
            {
                fileName += ".json";
            }
            else if (!extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("History file names must use the .json extension.");
            }

            string path = Path.Combine(_historyDirectory, fileName);
            GameHistoryJson.Save(path, historyToSave);
            System.Console.WriteLine("History saved to: " + path);
        }

        private static void ReplayHistory(string[] parts)
        {
            if (parts.Length < 2)
            {
                throw new ArgumentException("Usage: replay <file.json>");
            }

            string path = string.Join(" ", parts, 1, parts.Length - 1).Trim();
            if (!Path.IsPathRooted(path))
            {
                path = Path.Combine(_historyDirectory, path);
            }

            if (Path.GetExtension(path).Length == 0)
            {
                path += ".json";
            }

            GameHistory history = GameHistoryJson.Load(path);
            var replay = new GameHistoryReplay(history);
            System.Console.WriteLine("History has " + replay.TurnCount + " turns. Use next, back, seek <0-" + replay.TurnCount + ">, q (menu), or quit (exit).");
            PrintReplayState(replay);
            while (true)
            {
                System.Console.Write("replay> ");
                string? input = System.Console.ReadLine();
                if (input == null || input.Trim().Equals("q", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (input.Trim().Equals("quit", StringComparison.OrdinalIgnoreCase))
                {
                    _quitRequested = true;
                    return;
                }

                string[] replayParts = SplitCommand(input);
                if (replayParts.Length == 0)
                {
                    continue;
                }

                if (replayParts[0].Equals("next", StringComparison.OrdinalIgnoreCase))
                {
                    if (!replay.StepForward())
                    {
                        System.Console.WriteLine("End of history.");
                    }
                    else
                    {
                        GameHistoryTurn turn = replay.GetTurn(replay.CurrentTurnIndex - 1);
                        string action = string.IsNullOrEmpty(turn.Action) ? "move" : turn.Action;
                        string tilesPlayed = turn.TilesPlayed ?? string.Empty;
                        string tilesDrawn = turn.TilesDrawn ?? string.Empty;
                        System.Console.Write("Player " + (turn.PlayerIndex + 1) + " — " + action);
                        if (tilesPlayed.Length > 0)
                        {
                            System.Console.Write("; played ");
                            PrintTileCounts(tilesPlayed);
                        }

                        if (tilesDrawn.Length > 0)
                        {
                            System.Console.Write("; drew ");
                            PrintTileCounts(tilesDrawn);
                        }

                        System.Console.WriteLine();
                    }

                    PrintReplayState(replay);
                }
                else if (replayParts[0].Equals("back", StringComparison.OrdinalIgnoreCase))
                {
                    if (!replay.StepBackward())
                    {
                        System.Console.WriteLine("Beginning of history.");
                    }

                    PrintReplayState(replay);
                }
                else if (replayParts[0].Equals("seek", StringComparison.OrdinalIgnoreCase))
                {
                    int index = ParseRequiredInteger(replayParts, 1, "turn number");
                    replay.Seek(index);
                    PrintReplayState(replay);
                }
                else
                {
                    System.Console.WriteLine("Use next, back, seek <turn>, q, or quit.");
                }
            }
        }

        private static void PrintReplayState(GameHistoryReplay replay)
        {
            System.Console.WriteLine("State after " + replay.CurrentTurnIndex + "/" + replay.TurnCount + " turns:");
            PrintTable(replay.CurrentTable);
        }

        private static void PrintTable(IReadOnlyList<TileCounts> layouts)
        {
            if (layouts.Count == 0)
            {
                System.Console.WriteLine("The table is empty.");
                return;
            }

            System.Console.WriteLine("Table (all combinations):");
            PrintLayouts(layouts);
        }
    }
}
