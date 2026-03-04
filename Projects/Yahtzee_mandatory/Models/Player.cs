using System.Collections.Immutable;
using Microsoft.Extensions.Logging;

namespace Playground.Projects.Yahtzee.Models;

public record Player (string Name, YahtzeeCup YahtzeeCup)
{
	public override string ToString() => $"Player: {Name}, Hand: {YahtzeeCup}";
}
