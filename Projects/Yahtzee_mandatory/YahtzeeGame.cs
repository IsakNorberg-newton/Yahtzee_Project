using System.Collections.Immutable;
using Playground.Projects.Yahtzee.Extensions;
using Playground.Projects.Yahtzee.Models;
using Playground.Projects.Yahtzee.Logic;
using PlayGround.Extensions;

namespace Playground.Projects.Yahtzee;

public static class YahtzeeGame
{
    private static readonly YahtzeeSolver Solver = new();

    public static void RunSimulation()
    {
        Console.WriteLine("\n--- Starting Functional Yahtzee Simulation ---\n");

        // 1. Setup n Players entirely possible with 3+ players
        var initialPlayers = ImmutableList.Create(
            new Player("Alice", new YahtzeeCup()),   
            new Player("Bob", new YahtzeeCup()),
            new Player("Diana", new YahtzeeCup())
            /*
            ,
            new Player("Eve", new YahtzeeCup()),
            new Player("Frank", new YahtzeeCup()),
            new Player("Grace", new YahtzeeCup()),
            new Player("Hank", new YahtzeeCup()),
            new Player("Ivy", new YahtzeeCup()),
            new Player("Jack", new YahtzeeCup()),
            new Player("Katie", new YahtzeeCup()),
            new Player("Liam", new YahtzeeCup()),
            new Player("Mia", new YahtzeeCup()),
            new Player("Noah", new YahtzeeCup()),
            new Player("Olivia", new YahtzeeCup()),
            new Player("Patrick", new YahtzeeCup()),
            new Player("Quinn", new YahtzeeCup()),
            new Player("Ryan", new YahtzeeCup()),
            new Player("Sophia", new YahtzeeCup()),
            new Player("Thomas", new YahtzeeCup()),
            new Player("Uma", new YahtzeeCup()),
            new Player("Victor", new YahtzeeCup()),
            new Player("Wendy", new YahtzeeCup()),
            new Player("Xander", new YahtzeeCup()),
            new Player("Yara", new YahtzeeCup()),
            new Player("Zach", new YahtzeeCup())
            */
        );

        var initialState = new GameState(initialPlayers)
            .Tap(state => Console.WriteLine($"Initialized game with {state.Players.Count} players."));

        // 2. Play 13 Rounds
        var finalGameState = Enumerable.Range(1, 13)
            .Aggregate(initialState, (currentState, roundNum) => 
                currentState
                    .Map(state => PlayRound(state))
                    .Map(state => state with { CurrentRound = state.CurrentRound + 1 })
            );

        // 3. Print Results
        finalGameState.Tap(state => 
        {
            Console.WriteLine("\n--- FINAL SCORES ---");
            foreach (var p in state.Players)
            {
                Console.WriteLine($"{p.Player.Name} Total Score: {p.ScoreCard.TotalScore}");
                Console.WriteLine(p.ScoreCard.ToString());
            }

            var winner = state.Players.OrderByDescending(p => p.ScoreCard.TotalScore).First();
            Console.WriteLine($"\nWINNER: {winner.Player.Name} with {winner.ScoreCard.TotalScore} points!");
        });
    }

    private static GameState PlayRound(GameState state)
    {
        return state
            .Tap(s => Console.WriteLine($"\n=== Round {s.CurrentRound} ==="))
            // Pass the dynamic list of players into our recursive Fork method
            .Map(s => s with 
            { 
                Players = ProcessPlayersDynamically(s, s.Players) 
            })
            // Determine the round winner dynamically
            .Tap(newState => 
            {
                var roundScores = newState.Players
                    .Select(newP => new 
                    { 
                        newP.Player.Name, 
                        RoundScore = newP.ScoreCard.TotalScore - state.Players.First(oldP => oldP.Player.Name == newP.Player.Name).ScoreCard.TotalScore 
                    })
                    .GroupBy(x => x.RoundScore)
                    .OrderByDescending(g => g.Key)
                    .First(); 

                string winners = string.Join(" & ", roundScores.Select(x => x.Name));
                Console.WriteLine($"*** Round {newState.CurrentRound} Winner: {winners} ({roundScores.Key} pts) ***");
            });
    }

    // The Recursive Divide-and-Conquer Fork Function
    private static ImmutableList<PlayerState> ProcessPlayersDynamically(GameState state, ImmutableList<PlayerState> players)
    {
        // Base Cases
        if (players.Count == 0) return ImmutableList<PlayerState>.Empty;
        if (players.Count == 1) return ImmutableList.Create(ProcessPlayerTurn(players[0]));

        // Recursive Step: Split the list of players in half
        int mid = players.Count / 2;
        var leftHalf = players.Take(mid).ToImmutableList();
        var rightHalf = players.Skip(mid).ToImmutableList();

        // Fork the state: process the left half, process the right half, and combine!
        return state.Fork(
            s => ProcessPlayersDynamically(s, leftHalf),
            s => ProcessPlayersDynamically(s, rightHalf),
            (leftResult, rightResult) => leftResult.AddRange(rightResult) // Combiner
        );
    }

    private static PlayerState ProcessPlayerTurn(PlayerState pState)
    {
        Func<PlayerState, PlayerState> executeFullTurn = FunctionalExtensions.Compose<PlayerState, PlayerState, PlayerState>(
            ExecuteRollPhase,
            ExecuteScoringPhase
        );

        return executeFullTurn(pState);
    }

    private static PlayerState ExecuteRollPhase(PlayerState pState)
    {
        var roll1 = pState.Player.YahtzeeCup.ShakeAndRoll();
        var dice1 = roll1.dice.Select(d => (int)d.Pip).ToImmutableList();
        
        var keep1 = Solver.GetBestKeepSubset(dice1, pState.ScoreCard, 2);
        var roll2 = RollRemaining(keep1);
        
        var keep2 = Solver.GetBestKeepSubset(roll2, pState.ScoreCard, 1);
        var finalDice = RollRemaining(keep2);

        var finalCup = new YahtzeeCup { dice = finalDice.Select(p => new Die((DiePip)p)).ToImmutableList() };
        
        return pState with { Player = pState.Player with { YahtzeeCup = finalCup } };
    }

    private static ImmutableList<int> RollRemaining(ImmutableList<int> keptDice)
    {
        int needed = 5 - keptDice.Count;
        if (needed == 0) return keptDice;

        var newRolls = new CupOfDice(needed).ShakeAndRoll().dice.Select(d => (int)d.Pip);
        return keptDice.AddRange(newRolls);
    }

    private static PlayerState ExecuteScoringPhase(PlayerState pState)
    {
        var diceInts = pState.Player.YahtzeeCup.dice.Select(d => (int)d.Pip).ToImmutableList();
        var (bestCategory, _) = Solver.GetOptimalDecision(diceInts, pState.ScoreCard);

        var categoryToFill = bestCategory.Map(cat => cat)
            .Alt(
                cat => pState.ScoreCard.IsBoxAvailable(cat) ? cat : (YahtzeeCategory?)null,
                cat => GetFirstAvailableCategory(pState.ScoreCard) 
            ) ?? YahtzeeCategory.Chance;

        int finalScore = YahtzeeSolver.CalculateScore(diceInts, categoryToFill, pState.ScoreCard);
        var updatedCard = pState.ScoreCard.FillBox(categoryToFill, finalScore);

        bool isYahtzee = diceInts.GroupBy(p => p).Any(g => g.Count() == 5);
        if (isYahtzee && pState.ScoreCard.Scores[YahtzeeCategory.Yahtzee] == 50)
        {
            updatedCard = updatedCard.AddYahtzeeBonus();
        }

        return pState
            .Tap(p => Console.WriteLine($"{p.Player.Name} rolled [{string.Join(",", diceInts)}] -> Chose {categoryToFill} for {finalScore} pts"))
            .Map(p => p with { ScoreCard = updatedCard });
    }

    private static YahtzeeCategory? GetFirstAvailableCategory(ScoreCard card)
    {
        return Enum.GetValues<YahtzeeCategory>()
            .FirstOrDefault(cat => card.IsBoxAvailable(cat));
    }
}