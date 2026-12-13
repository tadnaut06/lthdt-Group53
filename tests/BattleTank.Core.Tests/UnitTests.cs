using BattleTank.Core.AI;
using BattleTank.Core.Entities;
using BattleTank.Core.Exceptions;
using BattleTank.Core.Models;
using BattleTank.Core.Patterns;
using BattleTank.Core.Rules;
using BattleTank.Core.Tests.Fakes;
using Xunit;

namespace BattleTank.Core.Tests
{
	public class UnitTests
	{
		[Fact]
		public void PlayerCore_TakeDamage_ProtectsZeroHpInvariant()
		{
			var player = new PlayerCore(1, CoreTankRole.Sniper, new GameBalanceConfig(), new Vec2(100, 100));
			player.TakeDamage(999, singlePlayer: true);

			Assert.Equal(0, player.CurrentHp);
			Assert.True(player.IsDead);
			Assert.False(player.IsAlive);
		}

		[Fact]
		public void PlayerCore_Heal_NeverExceedsMaxHp()
		{
			var player = new PlayerCore(1, CoreTankRole.Tanker, new GameBalanceConfig(), Vec2.Zero);
			player.TakeDamage(2, singlePlayer: false);
			player.Heal(50);

			Assert.Equal(player.MaxHp, player.CurrentHp);
		}

		[Fact]
		public void PlayerCore_TankerSkill_GrantsInvincibility()
		{
			var player = new PlayerCore(2, CoreTankRole.Tanker, new GameBalanceConfig(), Vec2.Zero);
			player.AddRage(100);

			bool activated = player.TryActivateSkill();
			player.TakeDamage(4, singlePlayer: false);

			Assert.True(activated);
			Assert.True(player.IsInvincible);
			Assert.Equal(5, player.CurrentHp);
		}

		[Fact]
		public void PlayerCore_CoopDowned_CanBeRevivedByHeal()
		{
			var player = new PlayerCore(1, CoreTankRole.Sniper, new GameBalanceConfig(), Vec2.Zero);
			player.TakeDamage(3, singlePlayer: false);

			Assert.True(player.IsDowned);
			Assert.False(player.IsDead);

			player.Heal(1);
			Assert.False(player.IsDowned);
			Assert.Equal(player.MaxHp, player.CurrentHp);
		}

		[Fact]
		public void RuleEngine_PauseFromMenu_ThrowsInvalidGameStateException()
		{
			var engine = new RuleEngine();
			Assert.Throws<InvalidGameStateException>(() => engine.Pause());
		}

		[Fact]
		public void RuleEngine_PauseAndResume_RestoresPreviousState()
		{
			var engine = new RuleEngine();
			engine.StartMatch();
			engine.BeginWave(1);

			engine.Pause();
			Assert.Equal(CoreGameState.Paused, engine.State);

			engine.Resume();
			Assert.Equal(CoreGameState.WaveActive, engine.State);
		}

		[Fact]
		public void RuleEngine_BeginOutOfRangeWave_ThrowsInvalidLevelDataException()
		{
			var engine = new RuleEngine();
			Assert.Throws<InvalidLevelDataException>(() => engine.BeginWave(11));
		}

		[Fact]
		public void CollisionDetector_AABBAndBeamAndMapBounds_WorkAccurately()
		{
			Assert.True(CollisionDetector.OverlapsAABB(new Vec2(10, 10), new Vec2(7, 7), new Vec2(20, 10), new Vec2(7, 7)));
			Assert.False(CollisionDetector.OverlapsAABB(new Vec2(10, 10), new Vec2(7, 7), new Vec2(30, 10), new Vec2(7, 7)));

			Assert.True(CollisionDetector.IsHitByBeam(new Vec2(0, 0), Vec2.Right, new Vec2(120, 10), 580f, 16f));
			Assert.False(CollisionDetector.IsHitByBeam(new Vec2(0, 0), Vec2.Right, new Vec2(-20, 0), 580f, 16f));

			Assert.True(CollisionDetector.IsInsideMap(new Vec2(256, 256), 7f, 512f, 512f));
			Assert.False(CollisionDetector.IsInsideMap(new Vec2(3, 256), 7f, 512f, 512f));
		}

		[Fact]
		public void AIStrategy_RuntimeSwap_ChangesMovementDecision()
		{
			var enemy = new EnemyCore(4, 40f, new BaseHunterAI(), new Vec2(100, 100));
			bool[] allClear = { true, true, true, true };
			Vec2 dirToBase = enemy.DecideNextDirection(new Vec2(100, -50), new Vec2(100, 450), allClear);
			Assert.Equal(Vec2.Down, dirToBase);

			enemy.SetStrategy(new PlayerChaserAI());
			Vec2 dirToPlayer = enemy.DecideNextDirection(new Vec2(100, -50), new Vec2(100, 450), allClear);
			Assert.Equal(Vec2.Up, dirToPlayer);
		}

		[Fact]
		public void ObjectPool_AcquireAndRelease_ReusesInstances()
		{
			var pool = new ObjectPool<BulletCore>(() => new BulletCore(), b => b.Active = false, initialSize: 2);
			Assert.Equal(2, pool.PooledCount);

			var b1 = pool.Acquire();
			b1.Reset(Vec2.Zero, Vec2.Up, 300f, 1, 100f, true);
			Assert.Equal(1, pool.ActiveCount);

			pool.Release(b1);
			Assert.False(b1.Active);
			Assert.Equal(0, pool.ActiveCount);
			Assert.Equal(2, pool.PooledCount);
		}

		[Fact]
		public void FakeInputProvider_StubsPlayerMovementAndActions()
		{
			var input = new FakeInputProvider();
			input.MoveInputs[1] = Vec2.Right;
			input.ShootInputs[1] = true;

			Assert.Equal(Vec2.Right, input.GetMoveInput(1));
			Assert.True(input.IsShootPressed(1));
			Assert.False(input.IsSkillJustPressed(1));
		}

		[Fact]
		public void BulletCore_MaxRange_DeactivatesWhenExceeded()
		{
			var bullet = new BulletCore();
			bullet.Reset(Vec2.Zero, Vec2.Right, 100f, 1, 135f, true);

			Assert.True(bullet.Step(1.0f));
			Assert.False(bullet.Step(0.5f));
		}

		[Theory]
		[InlineData(EnemyAIType.BaseHunter, "BaseHunter")]
		[InlineData(EnemyAIType.PlayerChaser, "PlayerChaser")]
		[InlineData(EnemyAIType.Flanker, "Flanker")]
		public void EnemyAIFactory_Create_ReturnsExpectedStrategy(EnemyAIType aiType, string expectedName)
		{
			var strategy = EnemyAIFactory.Create(aiType);
			Assert.Equal(expectedName, strategy.Name);
		}
	}
}
