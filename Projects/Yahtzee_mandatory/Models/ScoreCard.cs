using System.Collections.Immutable;

namespace Playground.Projects.Yahtzee.Models;

public enum YahtzeeCategory
{
    Ones, Twos, Threes, Fours, Fives, Sixes,
    ThreeOfAKind, FourOfAKind, FullHouse, SmallStraight, LargeStraight, Yahtzee, Chance
}

public record ScoreCard(ImmutableDictionary<YahtzeeCategory, int?> Scores, int YahtzeeBonuses = 0)
{
    public ScoreCard() : this(Enum.GetValues<YahtzeeCategory>().ToImmutableDictionary(c => c, c => (int?)null), 0) { }

    public bool IsBoxAvailable(YahtzeeCategory category) => Scores[category] == null;

    public ScoreCard FillBox(YahtzeeCategory category, int score) 
    {
        var newScores = Scores.SetItem(category, score);
        return this with { Scores = newScores };
    }

    public ScoreCard AddYahtzeeBonus() => this with { YahtzeeBonuses = YahtzeeBonuses + 1 };

    public int UpperSectionScore => Scores.Where(s => s.Key <= YahtzeeCategory.Sixes).Sum(s => s.Value ?? 0);
    public int UpperSectionBonus => UpperSectionScore >= 63 ? 35 : 0;
    
    public int LowerSectionScore => Scores.Where(s => s.Key > YahtzeeCategory.Sixes).Sum(s => s.Value ?? 0);

    public int TotalScore => UpperSectionScore + UpperSectionBonus + LowerSectionScore + (YahtzeeBonuses * 100);

    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("ScoreCard:");
        foreach (var category in Enum.GetValues<YahtzeeCategory>())
        {
            sb.AppendLine($"  {category,-15}: {Scores[category]?.ToString() ?? "-"}");
        }
        sb.AppendLine($"  {new string('-', 20)}");
        sb.AppendLine($"  Upper Score    : {UpperSectionScore}");
        sb.AppendLine($"  Upper Bonus    : {UpperSectionBonus}");
        if (YahtzeeBonuses > 0)
            sb.AppendLine($"  Yahtzee Bonus  : {YahtzeeBonuses * 100} ({YahtzeeBonuses} extra)");
        sb.AppendLine($"  Total Score    : {TotalScore}");
        return sb.ToString();
    }
}