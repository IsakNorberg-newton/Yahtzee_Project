using System.Collections.Immutable;

namespace Playground.Projects.Yahtzee.Models;

public static class DiceMath
{
    // Pre-calculated unique combinations and their counts out of 6^N
    // Key: Number of dice (1-5), Value: List of (Sorted Dice string, Count, Probability)
    public static readonly Dictionary<int, List<DiceCombination>> UniqueRolls = new();

    static DiceMath()
    {
        for (int i = 1; i <= 5; i++)
        {
            UniqueRolls[i] = CalculateUniqueRolls(i);
        }
    }

    public record DiceCombination(ImmutableList<int> Dice, int Count, double Probability);

    private static List<DiceCombination> CalculateUniqueRolls(int n)
    {
        var counts = new Dictionary<string, int>();
        int totalPermutations = (int)Math.Pow(6, n);

        // Recursive generation of all 6^n permutations
        GeneratePermutations(n, new List<int>(), counts);

        return counts.Select(kvp => 
        {
            var pips = kvp.Key.Select(c => c - '0').ToImmutableList();
            return new DiceCombination(pips, kvp.Value, (double)kvp.Value / totalPermutations);
        }).ToList();
    }

    private static void GeneratePermutations(int remaining, List<int> current, Dictionary<string, int> counts)
    {
        if (remaining == 0)
        {
            var key = string.Concat(current.OrderBy(x => x));
            counts[key] = counts.GetValueOrDefault(key) + 1;
            return;
        }

        for (int i = 1; i <= 6; i++)
        {
            current.Add(i);
            GeneratePermutations(remaining - 1, current, counts);
            current.RemoveAt(current.Count - 1);
        }
    }

    // Returns all 32 possible subsets of dice to keep
    public static IEnumerable<ImmutableList<int>> GetKeepSubsets(ImmutableList<int> dice)
    {
        int n = dice.Count;
        for (int i = 0; i < (1 << n); i++)
        {
            var subset = new List<int>();
            for (int bit = 0; bit < n; bit++)
            {
                if ((i & (1 << bit)) != 0)
                {
                    subset.Add(dice[bit]);
                }
            }
            yield return subset.ToImmutableList();
        }
    }
}