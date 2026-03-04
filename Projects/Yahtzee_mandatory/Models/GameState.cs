using System.Collections.Immutable;

namespace Playground.Projects.Yahtzee.Models;

public record PlayerState(Player Player, ScoreCard ScoreCard);

public record GameState(ImmutableList<PlayerState> Players, int CurrentRound)
{
    public GameState(ImmutableList<Player> initialPlayers) 
        : this(initialPlayers.Select(p => new PlayerState(p, new ScoreCard())).ToImmutableList(), 1) { }
}