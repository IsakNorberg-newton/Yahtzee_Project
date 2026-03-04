using System.Collections.Immutable;
using Playground.Projects.Yahtzee.Models;
using System.Threading.Tasks;

namespace Playground.Projects.Yahtzee.Logic;

public class YahtzeeSolver
{
    private static readonly double[] _evTable = new double[1 << 19];
    private static bool _initialized = false;
    private static readonly object _initLock = new();
    
    // Pre-calculated scores for all 252 unique rolls and 13 categories
    private static readonly int[,] _rollScores = new int[252, 13];
    private static readonly double[] _rollProbs = new double[252];

    private readonly List<YahtzeeCategory> _allCategories;

    public YahtzeeSolver()
    {
        _allCategories = Enum.GetValues<YahtzeeCategory>().ToList();
        InitializeExactEV();
    }

    private void InitializeExactEV()
    {
        lock (_initLock)
        {
            if (_initialized) return;

            // 1. Pre-calculate Roll Scores and Probabilities
            var uniqueRolls = DiceMath.UniqueRolls[5].ToList();
            for (int r = 0; r < uniqueRolls.Count; r++)
            {
                _rollProbs[r] = uniqueRolls[r].Probability;
                for (int c = 0; c < 13; c++)
                {
                    _rollScores[r, c] = CalculateBaseScore(uniqueRolls[r].Dice.ToList(), (YahtzeeCategory)c);
                }
            }

            // 2. Multi-threaded Bottom-up DP
            var masksByCount = new List<int>[14];
            for (int i = 0; i < 14; i++) masksByCount[i] = new List<int>();
            for (int i = 0; i < (1 << 13); i++)
            {
                int count = 0; int temp = i;
                while (temp > 0) { temp &= (temp - 1); count++; }
                masksByCount[count].Add(i);
            }

            for (int count = 1; count <= 13; count++)
            {
                var currentMasks = masksByCount[count];
                Parallel.ForEach(currentMasks, mask =>
                {
                    for (int upper = 0; upper <= 63; upper++)
                    {
                        double turnEV = 0;
                        for (int r = 0; r < 252; r++)
                        {
                            double bestMove = 0;
                            for (int c = 0; c < 13; c++)
                            {
                                if ((mask & (1 << c)) != 0)
                                {
                                    int score = _rollScores[r, c];
                                    int nextUpper = (c < 6) ? Math.Min(63, upper + score) : upper;
                                    double bonus = (upper < 63 && nextUpper >= 63) ? 35 : 0;
                                    
                                    double moveVal = score + bonus + _evTable[((mask ^ (1 << c)) << 6) | nextUpper];
                                    if (moveVal > bestMove) bestMove = moveVal;
                                }
                            }
                            turnEV += _rollProbs[r] * bestMove;
                        }
                        _evTable[(mask << 6) | upper] = turnEV;
                    }
                });
            }
            _initialized = true;
        }
    }

    public static int CalculateScore(IEnumerable<int> dice, YahtzeeCategory category, ScoreCard currentCard)
    {
        var pips = dice.ToList();
        var groups = pips.GroupBy(p => p).ToDictionary(g => g.Key, g => g.Count());
        
        bool isYahtzee = groups.Values.Any(v => v == 5);
        bool yahtzeeFilled = !currentCard.IsBoxAvailable(YahtzeeCategory.Yahtzee) && currentCard.Scores[YahtzeeCategory.Yahtzee] == 50;
        
        if (isYahtzee && yahtzeeFilled)
        {
            if (category == YahtzeeCategory.Yahtzee) return 0;
            int val = pips[0];
            if (category == (YahtzeeCategory)(val - 1)) return val * 5;
            return category switch {
                YahtzeeCategory.FullHouse => 25,
                YahtzeeCategory.SmallStraight => 30,
                YahtzeeCategory.LargeStraight => 40,
                _ => CalculateBaseScore(pips, category) 
            };
        }
        return CalculateBaseScore(pips, category);
    }

    private static int CalculateBaseScore(List<int> pips, YahtzeeCategory category)
    {
        var groups = pips.GroupBy(p => p).ToDictionary(g => g.Key, g => g.Count());
        int sum = pips.Sum();
        return category switch
        {
            YahtzeeCategory.Ones => pips.Count(p => p == 1),
            YahtzeeCategory.Twos => pips.Count(p => p == 2) * 2,
            YahtzeeCategory.Threes => pips.Count(p => p == 3) * 3,
            YahtzeeCategory.Fours => pips.Count(p => p == 4) * 4,
            YahtzeeCategory.Fives => pips.Count(p => p == 5) * 5,
            YahtzeeCategory.Sixes => pips.Count(p => p == 6) * 6,
            YahtzeeCategory.ThreeOfAKind => groups.Values.Any(v => v >= 3) ? sum : 0,
            YahtzeeCategory.FourOfAKind => groups.Values.Any(v => v >= 4) ? sum : 0,
            YahtzeeCategory.FullHouse => (groups.Values.Any(v => v == 3) && groups.Values.Any(v => v == 2)) ? 25 : 0,
            YahtzeeCategory.SmallStraight => IsStraight(pips, 4) ? 30 : 0,
            YahtzeeCategory.LargeStraight => IsStraight(pips, 5) ? 40 : 0,
            YahtzeeCategory.Yahtzee => groups.Values.Any(v => v == 5) ? 50 : 0,
            YahtzeeCategory.Chance => sum,
            _ => 0
        };
    }

    private static bool IsStraight(List<int> dice, int length)
    {
        var distinct = dice.Distinct().OrderBy(x => x).ToList();
        int count = 1; int maxCount = 1;
        for (int i = 0; i < distinct.Count - 1; i++)
        {
            if (distinct[i + 1] == distinct[i] + 1) { count++; maxCount = Math.Max(maxCount, count); }
            else count = 1;
        }
        return maxCount >= length;
    }

    public (YahtzeeCategory category, double val) GetOptimalDecision(ImmutableList<int> dice, ScoreCard card)
    {
        int availableMask = 0;
        foreach (var cat in Enum.GetValues<YahtzeeCategory>())
            if (card.IsBoxAvailable(cat)) availableMask |= (1 << (int)cat);

        YahtzeeCategory bestCat = YahtzeeCategory.Chance;
        double maxTotal = -1000;

        foreach (YahtzeeCategory cat in Enum.GetValues<YahtzeeCategory>())
        {
            int bit = 1 << (int)cat;
            if ((availableMask & bit) != 0)
            {
                int score = CalculateScore(dice, cat, card);
                int nextUpper = Math.Min(63, card.UpperSectionScore + ((int)cat < 6 ? score : 0));
                double bonusImpact = (card.UpperSectionScore < 63 && nextUpper >= 63) ? 35 : 0;
                
                int bonusPoints = 0;
                bool isYahtzee = dice.GroupBy(p => p).Any(g => g.Count() == 5);
                if (isYahtzee && !card.IsBoxAvailable(YahtzeeCategory.Yahtzee) && card.Scores[YahtzeeCategory.Yahtzee] == 50)
                    bonusPoints = 100;

                double futureValue = _evTable[((availableMask ^ bit) << 6) | nextUpper];
                double total = score + bonusPoints + bonusImpact + futureValue;

                if (total > maxTotal) { maxTotal = total; bestCat = cat; }
            }
        }
        return (bestCat, maxTotal);
    }

    public ImmutableList<int> GetBestKeepSubset(ImmutableList<int> currentDice, ScoreCard card, int rollsRemaining)
    {
        var subsets = DiceMath.GetKeepSubsets(currentDice).ToList();
        ImmutableList<int> bestSubset = currentDice;
        double maxEV = -1000;

        foreach (var subset in subsets)
        {
            int diceToRoll = 5 - subset.Count;
            double subsetEV = 0;

            if (diceToRoll == 0)
                subsetEV = GetOptimalDecision(subset, card).val;
            else
            {
                foreach (var roll in DiceMath.UniqueRolls[diceToRoll])
                {
                    var fullRoll = subset.Concat(roll.Dice).ToImmutableList();
                    subsetEV += roll.Probability * GetOptimalDecision(fullRoll, card).val;
                }
            }

            if (subsetEV > maxEV) { maxEV = subsetEV; bestSubset = subset; }
        }
        return bestSubset;
    }
}