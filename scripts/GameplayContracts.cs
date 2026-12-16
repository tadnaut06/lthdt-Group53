global using GameState = BattleTank.Core.Models.CoreGameState;
global using TankRole = BattleTank.Core.Models.CoreTankRole;
global using SupplyRewardType = BattleTank.Core.Models.CoreSupplyReward;
using Godot;

public interface IEnemyTarget
{
	float HitRadius { get; }
	void TakeDamage(int damage, Vector2 direction, PlayerTank attacker);
}
