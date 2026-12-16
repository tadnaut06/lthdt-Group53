using System;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;

namespace BattleTank.Core.AI
{
	public abstract class TacticalAIStrategyBase : IAIStrategy
	{
		protected static readonly Vec2[] CardinalDirs = { Vec2.Up, Vec2.Down, Vec2.Left, Vec2.Right };
		public abstract string Name { get; }

		public Vec2 ChooseDirection(Vec2 selfPos, Vec2 currentDir, Vec2? nearestPlayerPos, Vec2 basePos, bool[] clearDirs, float jitter)
		{
			Vec2 target = SelectTarget(selfPos, nearestPlayerPos, basePos);
			Vec2 toTarget = (target - selfPos).Normalized();

			Vec2 bestDir = currentDir;
			float bestScore = float.NegativeInfinity;

			for (int i = 0; i < CardinalDirs.Length; i++)
			{
				Vec2 candidate = CardinalDirs[i];
				bool clear = clearDirs != null && i < clearDirs.Length ? clearDirs[i] : true;

				float score = clear ? 10f : -20f;
				score += candidate.Dot(toTarget) * TargetWeight;
				if (candidate == -currentDir) score -= 2.5f;
				score += jitter * ((i % 2 == 0) ? 1f : -1f);

				if (score > bestScore)
				{
					bestScore = score;
					bestDir = candidate;
				}
			}

			return bestDir;
		}

		protected virtual float TargetWeight => 3.5f;
		protected abstract Vec2 SelectTarget(Vec2 selfPos, Vec2? nearestPlayerPos, Vec2 basePos);
	}

	/// <summary>Ưu tiên tiến về căn cứ Đại Bàng.</summary>
	public sealed class BaseHunterAI : TacticalAIStrategyBase
	{
		public override string Name => "BaseHunter";

		protected override Vec2 SelectTarget(Vec2 selfPos, Vec2? nearestPlayerPos, Vec2 basePos)
		{
			if (nearestPlayerPos.HasValue && selfPos.DistanceTo(nearestPlayerPos.Value) < 90f)
				return nearestPlayerPos.Value;
			return basePos;
		}
	}

	/// <summary>Ưu tiên truy đuổi người chơi gần nhất trong tầm 220px.</summary>
	public sealed class PlayerChaserAI : TacticalAIStrategyBase
	{
		public override string Name => "PlayerChaser";
		protected override float TargetWeight => 4.2f;

		protected override Vec2 SelectTarget(Vec2 selfPos, Vec2? nearestPlayerPos, Vec2 basePos)
		{
			if (nearestPlayerPos.HasValue && selfPos.DistanceTo(nearestPlayerPos.Value) <= 220f)
				return nearestPlayerPos.Value;
			return basePos;
		}
	}

	/// <summary>Đánh bọc sườn: lệch trục sang hai cánh trước khi áp sát mục tiêu.</summary>
	public sealed class FlankerAI : TacticalAIStrategyBase
	{
		public override string Name => "Flanker";

		protected override Vec2 SelectTarget(Vec2 selfPos, Vec2? nearestPlayerPos, Vec2 basePos)
		{
			Vec2 anchor = nearestPlayerPos ?? basePos;
			float offsetX = selfPos.X < anchor.X ? -48f : 48f;
			return new Vec2(anchor.X + offsetX, anchor.Y);
		}
	}

	/// <summary>
	/// Registry ánh xạ loại AI sang hàm tạo IAIStrategy,
	/// hỗ trợ đăng ký thêm AI mới mà không sửa EnemyTank (OCP).
	/// </summary>
	public static class EnemyAIFactory
	{
		private static readonly System.Collections.Generic.Dictionary<EnemyAIType, Func<IAIStrategy>> Creators = new()
		{
			[EnemyAIType.BaseHunter] = () => new BaseHunterAI(),
			[EnemyAIType.PlayerChaser] = () => new PlayerChaserAI(),
			[EnemyAIType.Flanker] = () => new FlankerAI(),
			[EnemyAIType.Sentinel] = () => new SentinelAI()
		};

		private static readonly EnemyAIType[] Types = Enum.GetValues<EnemyAIType>();
		public static EnemyAIType SelectType(uint sample) => Types[sample % (uint)Types.Length];

		public static void Register(EnemyAIType type, Func<IAIStrategy> creator)
		{
			if (creator == null) throw new ArgumentNullException(nameof(creator));
			Creators[type] = creator;
		}

		public static IAIStrategy Create(EnemyAIType type)
		{
			return Creators.TryGetValue(type, out var creator)
				? creator()
				: new PlayerChaserAI();
		}
	}
}
