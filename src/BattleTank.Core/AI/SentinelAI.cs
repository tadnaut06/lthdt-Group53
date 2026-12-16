using BattleTank.Core.Models;

namespace BattleTank.Core.AI;

// Stay outside close contact, then move toward the midpoint between the player and base.
public sealed class SentinelAI : TacticalAIStrategyBase
{
	public override string Name => "Sentinel";

	protected override Vec2 SelectTarget(Vec2 selfPos, Vec2? nearestPlayerPos, Vec2 basePos)
	{
		if (nearestPlayerPos is not Vec2 player) return basePos;
		var away = selfPos - player;
		if (away.Length() >= 72f) return (player + basePos) * 0.5f;
		return selfPos + (away == Vec2.Zero ? Vec2.Up : away);
	}
}
