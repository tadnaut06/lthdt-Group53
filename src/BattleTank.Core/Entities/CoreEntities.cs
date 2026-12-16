using System;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;

namespace BattleTank.Core.Entities
{
	public class BaseCore : IDamageable
	{
		public int MaxHp { get; }
		public int CurrentHp { get; private set; }
		public bool IsAlive => CurrentHp > 0;
		public Vec2 Position { get; }

		public event Action<int, int> HpChanged;
		public event Action Destroyed;

		public BaseCore(int maxHp, Vec2 position)
		{
			MaxHp = Math.Max(1, maxHp);
			CurrentHp = MaxHp;
			Position = position;
		}

		public void TakeDamage(int damage)
		{
			if (!IsAlive || damage <= 0) return;
			CurrentHp = Math.Max(0, CurrentHp - damage);
			HpChanged?.Invoke(CurrentHp, MaxHp);
			if (CurrentHp <= 0) Destroyed?.Invoke();
		}

		public void Repair(int amount)
		{
			if (!IsAlive || amount <= 0) return;
			CurrentHp = Math.Min(MaxHp, CurrentHp + amount);
			HpChanged?.Invoke(CurrentHp, MaxHp);
		}

		public void SetHp(int hp)
		{
			CurrentHp = Math.Clamp(hp, 0, MaxHp);
			HpChanged?.Invoke(CurrentHp, MaxHp);
		}
	}

	public class PlayerCore : IDamageable
	{
		public const int MaxRageLimit = 100;

		public int PlayerId { get; }
		public CoreTankRole Role { get; private set; }
		public int MaxHp { get; private set; }
		public int CurrentHp { get; private set; }
		public int CurrentRage { get; private set; }
		public float Speed { get; private set; }
		public bool IsDowned { get; private set; }
		public bool IsDead { get; private set; }
		public bool IsSkillActive { get; private set; }
		public bool IsInvincible => IsSkillActive && Role == CoreTankRole.Tanker;
		public bool IsAlive => !IsDead;
		public bool IsSkillReady => CurrentRage >= MaxRageLimit && !IsSkillActive && !IsDowned && !IsDead;
		public Vec2 Position { get; set; }

		public event Action<int, int, int> HpChanged;
		public event Action<int> Died;

		public PlayerCore(int playerId, CoreTankRole role, GameBalanceConfig config, Vec2 startPos)
		{
			PlayerId = playerId;
			Position = startPos;
			ApplyRole(role, config);
		}

		public void ApplyRole(CoreTankRole role, GameBalanceConfig config)
		{
			Role = role;
			var stats = (config ?? new GameBalanceConfig()).GetRoleStats(role);
			MaxHp = Math.Max(1, stats.MaxHp);
			Speed = Math.Max(1f, stats.Speed);
			CurrentHp = MaxHp;
			CurrentRage = 0;
			IsDowned = false;
			IsDead = false;
			IsSkillActive = false;
		}

		public void TakeDamage(int damage) => TakeDamage(damage, singlePlayer: false);

		public void TakeDamage(int damage, bool singlePlayer)
		{
			if (IsDowned || IsDead || IsInvincible || damage <= 0) return;

			CurrentHp = Math.Max(0, CurrentHp - damage);
			HpChanged?.Invoke(PlayerId, CurrentHp, MaxHp);

			if (CurrentHp <= 0)
			{
				if (singlePlayer)
				{
					IsDead = true;
					Died?.Invoke(PlayerId);
				}
				else
				{
					IsDowned = true;
				}
			}
		}

		public void Heal(int amount)
		{
			if (IsDead || amount <= 0) return;
			if (IsDowned)
			{
				Revive();
				return;
			}
			CurrentHp = Math.Min(MaxHp, CurrentHp + amount);
			HpChanged?.Invoke(PlayerId, CurrentHp, MaxHp);
		}

		public void Revive()
		{
			if (IsDead) return;
			IsDowned = false;
			CurrentHp = MaxHp;
			HpChanged?.Invoke(PlayerId, CurrentHp, MaxHp);
		}

		public void AddRage(int amount)
		{
			if (IsDead || amount <= 0) return;
			CurrentRage = Math.Min(MaxRageLimit, CurrentRage + amount);
		}

		public bool TryActivateSkill()
		{
			if (!IsSkillReady) return false;
			CurrentRage = 0;
			IsSkillActive = true;
			return true;
		}

		public void EndSkill() => IsSkillActive = false;

		public void RestoreState(int hp, int rage, bool isDead, Vec2 pos)
		{
			IsDead = isDead;
			IsDowned = false;
			CurrentHp = Math.Clamp(hp, 0, MaxHp);
			CurrentRage = Math.Clamp(rage, 0, MaxRageLimit);
			Position = pos;
			HpChanged?.Invoke(PlayerId, CurrentHp, MaxHp);
		}
	}

	public class EnemyCore : IDamageable
	{
		public int MaxHp { get; }
		public int CurrentHp { get; private set; }
		public float Speed { get; }
		public bool IsAlive => CurrentHp > 0;
		public Vec2 Position { get; set; }
		public Vec2 Direction { get; set; } = Vec2.Down;
		public IAIStrategy Strategy { get; private set; }

		public event Action Died;

		public EnemyCore(int maxHp, float speed, IAIStrategy strategy, Vec2 pos)
		{
			MaxHp = Math.Max(1, maxHp);
			CurrentHp = MaxHp;
			Speed = Math.Max(1f, speed);
			Strategy = strategy;
			Position = pos;
		}

		public void SetStrategy(IAIStrategy strategy)
		{
			if (strategy != null) Strategy = strategy;
		}

		public Vec2 DecideNextDirection(Vec2? nearestPlayerPos, Vec2 basePos, bool[] clearDirs, float jitter = 0f)
		{
			if (!IsAlive || Strategy == null) return Direction;
			Direction = Strategy.ChooseDirection(Position, Direction, nearestPlayerPos, basePos, clearDirs, jitter);
			return Direction;
		}

		public void TakeDamage(int damage)
		{
			if (!IsAlive || damage <= 0) return;
			CurrentHp = Math.Max(0, CurrentHp - damage);
			if (CurrentHp <= 0) Died?.Invoke();
		}
	}

	public class BulletCore
	{
		public Vec2 Position { get; set; }
		public Vec2 Direction { get; set; } = Vec2.Up;
		public float Speed { get; set; } = 350f;
		public int Damage { get; set; } = 1;
		public float MaxRange { get; set; } = 0f;
		public float Traveled { get; private set; }
		public void RestoreDistance(float distance)
		{
			if (distance < 0 || !float.IsFinite(distance) || (MaxRange > 0 && distance >= MaxRange))
				throw new System.ArgumentOutOfRangeException(nameof(distance));
			Traveled = distance;
		}
		public bool FromPlayer { get; set; } = true;
		public bool Active { get; set; } = false;

		public void Reset(Vec2 pos, Vec2 dir, float speed, int damage, float maxRange, bool fromPlayer)
		{
			Position = pos;
			Direction = dir.Normalized();
			Speed = Math.Max(1f, speed);
			Damage = Math.Max(1, damage);
			MaxRange = maxRange;
			Traveled = 0f;
			FromPlayer = fromPlayer;
			Active = true;
		}

		public bool Step(float dt)
		{
			if (!Active || dt <= 0f) return Active;
			float dist = Speed * dt;
			Position += Direction * dist;
			Traveled += dist;
			if (MaxRange > 0f && Traveled >= MaxRange)
			{
				Active = false;
			}
			return Active;
		}
	}

	public static class CollisionDetector
	{
		public static bool OverlapsAABB(Vec2 posA, Vec2 halfSizeA, Vec2 posB, Vec2 halfSizeB)
		{
			return MathF.Abs(posA.X - posB.X) < (halfSizeA.X + halfSizeB.X)
				&& MathF.Abs(posA.Y - posB.Y) < (halfSizeA.Y + halfSizeB.Y);
		}

		public static bool IsInsideMap(Vec2 pos, float halfExtent, float mapWidth, float mapHeight)
		{
			return pos.X - halfExtent >= 0f && pos.X + halfExtent <= mapWidth
				&& pos.Y - halfExtent >= 0f && pos.Y + halfExtent <= mapHeight;
		}

		public static bool IsHitByBeam(Vec2 origin, Vec2 facingDir, Vec2 targetPos, float beamLength, float hitRadius)
		{
			Vec2 norm = facingDir.Normalized();
			if (norm == Vec2.Zero) return false;
			Vec2 toTarget = targetPos - origin;
			float forward = toTarget.Dot(norm);
			if (forward < 0f || forward > beamLength) return false;
			float perp = MathF.Abs(toTarget.Cross(norm));
			return perp <= hitRadius;
		}
	}
}
