using System.Collections.Immutable;

namespace Playground.Projects.Yahtzee.Models;

public record YahtzeeCup : CupOfDice
{
    private IEnumerable<IGrouping<DiePip, Die>> DicePipGroups => this.dice.GroupBy(d => d.Pip);
    private IOrderedEnumerable<DiePip> SortedDicePips => this.dice.Select(d => d.Pip).OrderBy(v => v);
    
    private static readonly Dictionary<string, List<DiePip>> StraightsCombinations = new()
    {
        {"SmallStraight1", new List<DiePip> {DiePip.One, DiePip.Two, DiePip.Three, DiePip.Four}},
        {"SmallStraight2", new List<DiePip> {DiePip.Two, DiePip.Three, DiePip.Four, DiePip.Five}},
        {"SmallStraight3", new List<DiePip> {DiePip.Three, DiePip.Four, DiePip.Five, DiePip.Six}},
        {"LargeStraight1", new List<DiePip> {DiePip.One, DiePip.Two, DiePip.Three, DiePip.Four, DiePip.Five}},
        {"LargeStraight2", new List<DiePip> {DiePip.Two, DiePip.Three, DiePip.Four, DiePip.Five, DiePip.Six}}
    };

    public YahtzeeCup() : base(5) { }

    public override string ToString() => base.ToString();
    
    // Calculates the score based purely on the discriminator type
    public int Score => this switch
    {
        Ones => this.dice.Where(d => d.Pip == DiePip.One).Sum(d => (int)d.Pip),
        Twos => this.dice.Where(d => d.Pip == DiePip.Two).Sum(d => (int)d.Pip),
        Threes => this.dice.Where(d => d.Pip == DiePip.Three).Sum(d => (int)d.Pip),
        Fours => this.dice.Where(d => d.Pip == DiePip.Four).Sum(d => (int)d.Pip),
        Fives => this.dice.Where(d => d.Pip == DiePip.Five).Sum(d => (int)d.Pip),
        Sixes => this.dice.Where(d => d.Pip == DiePip.Six).Sum(d => (int)d.Pip),
        ThreeOfAKind => this.dice.Sum(d => (int)d.Pip),
        FourOfAKind => this.dice.Sum(d => (int)d.Pip),
        FullHouse => 25,
        SmallStraight => 30,
        LargeStraight => 40,
        Yahtzee => 50,
        Chance => this.dice.Sum(d => (int)d.Pip),
        _ => 0
    };

    // Returns a descending list of possible combinations based on scores
    public ImmutableList<YahtzeeCup> GetYahtzeeCombination()
    {
        if (dice.Count != 5)
            return ImmutableList.Create<YahtzeeCup>(new NoCombination { dice = this.dice });

        var validCombinations = new List<YahtzeeCup>();

        // Upper Section and Chance are always technically applicable
        validCombinations.Add(new Ones { dice = this.dice });
        validCombinations.Add(new Twos { dice = this.dice });
        validCombinations.Add(new Threes { dice = this.dice });
        validCombinations.Add(new Fours { dice = this.dice });
        validCombinations.Add(new Fives { dice = this.dice });
        validCombinations.Add(new Sixes { dice = this.dice });
        validCombinations.Add(new Chance { dice = this.dice });

        // Lower Section validations (Fixed FourOfAKind check from == 4 to >= 4)
        bool isThreeOfAKind = DicePipGroups.Any(g => g.Count() >= 3);
        bool isFourOfAKind = DicePipGroups.Any(g => g.Count() >= 4);
        bool isYahtzee = DicePipGroups.Any(g => g.Count() == 5);
        bool isFullHouse = DicePipGroups.Any(g => g.Count() == 3) && DicePipGroups.Any(g => g.Count() == 2);
        
        bool isSmallStraight = StraightsCombinations
            .Where(kvp => kvp.Key.StartsWith("SmallStraight"))
            .Any(kvp => kvp.Value.All(pip => SortedDicePips.Contains(pip)));
       
        bool isLargeStraight = StraightsCombinations
            .Where(kvp => kvp.Key.StartsWith("LargeStraight"))
            .Any(kvp => kvp.Value.All(pip => SortedDicePips.Contains(pip)));

        // Only instantiate the complex records if the dice actually form them
        if (isThreeOfAKind) validCombinations.Add(new ThreeOfAKind { dice = this.dice });
        if (isFourOfAKind) validCombinations.Add(new FourOfAKind { dice = this.dice });
        if (isFullHouse) validCombinations.Add(new FullHouse { dice = this.dice });
        if (isSmallStraight) validCombinations.Add(new SmallStraight { dice = this.dice });
        if (isLargeStraight) validCombinations.Add(new LargeStraight { dice = this.dice });
        if (isYahtzee) validCombinations.Add(new Yahtzee { dice = this.dice });

        // LINQ: Sort descending by score and make it immutable
        return validCombinations
            .OrderByDescending(c => c.Score)
            .ToImmutableList();
    }
}

// Discriminators for Yahtzee combinations
public record Yahtzee : YahtzeeCup { }
public record LargeStraight : YahtzeeCup { }
public record SmallStraight : YahtzeeCup { }
public record FullHouse : YahtzeeCup { }
public record FourOfAKind : YahtzeeCup { }
public record ThreeOfAKind : YahtzeeCup { }
public record Sixes : YahtzeeCup { }
public record Fives : YahtzeeCup { }
public record Fours : YahtzeeCup { }
public record Threes : YahtzeeCup { }
public record Twos : YahtzeeCup { }
public record Ones : YahtzeeCup { }
public record Chance : YahtzeeCup { }
public record NoCombination : YahtzeeCup { }