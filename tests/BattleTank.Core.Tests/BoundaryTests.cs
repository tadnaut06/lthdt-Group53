using System.IO;
using System.Linq;
using BattleTank.Core.AI;
using BattleTank.Core.Entities;
using BattleTank.Core.Exceptions;
using BattleTank.Core.Infrastructure;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;
using BattleTank.Core.Rules;
using BattleTank.Core.Tests.Fakes;
using Xunit;

namespace BattleTank.Core.Tests;

public class BoundaryTests
{
	[Fact]
	public void ExactLethalHitEmitsOneDeathEvenAfterSecondContact()
	{
		var unit = new EnemyCore(4, 35, new FlankerAI(), Vec2.Zero);
		int deaths = 0;
		unit.Died += () => deaths++;
		IDamageable target = unit;
		target.TakeDamage(4);
		Assert.False(target.IsAlive);
		Assert.Equal(1, deaths);
		target.TakeDamage(1);
		Assert.Equal(1, deaths);
	}

	[Fact]
	public void DestroyedBaseCannotBeRepaired()
	{
		var eagle = new BaseCore(10, Vec2.Zero);
		eagle.TakeDamage(10);
		eagle.Repair(2);
		Assert.False(eagle.IsAlive);
		Assert.Equal(0, eagle.CurrentHp);
	}

	[Fact]
	public void TouchingEdgesAreNotAabbOverlap()
	{
		var half = new Vec2(7, 7);
		Assert.False(CollisionDetector.OverlapsAABB(Vec2.Zero, half, new Vec2(14, 0), half));
		Assert.True(CollisionDetector.OverlapsAABB(Vec2.Zero, half, new Vec2(13, 0), half));
	}

	[Fact]
	public void BeamIncludesFarCornerButExcludesOutsideAndBehind()
	{
		bool Hit(float x, float y) => CollisionDetector.IsHitByBeam(Vec2.Zero, Vec2.Right, new Vec2(x,y), 580, 22);
		Assert.True(Hit(580, 22));
		Assert.False(Hit(581, 22));
		Assert.False(Hit(100, 23));
		Assert.False(Hit(-1, 0));
	}

	[Fact]
	public void IntermissionCannotBeResumedBeforePause()
	{
		var rules = new RuleEngine();
		rules.BeginWave(4);
		rules.RecordWaveCleared();
		Assert.Throws<InvalidGameStateException>(rules.Resume);
		rules.Pause();
		rules.Resume();
		Assert.Equal(CoreGameState.Intermission, rules.State);
		Assert.Equal(250, rules.Score);
	}

	[Fact]
	public void FinalWaveWaitsForQueueAndLiveEnemies()
	{
		var rules = new RuleEngine();
		rules.BeginWave(10);
		Assert.False(rules.EvaluateVictory(1, 0));
		Assert.False(rules.EvaluateVictory(0, 1));
		Assert.True(rules.EvaluateVictory(0, 0));
	}

	[Fact]
	public void LeaderboardResolvesTieByWaveAtCutoff()
	{
		var store = new InMemorySaveStorage();
		var board = new Leaderboard(store, "local");
		for (int i = 0; i < 10; i++)
			board.Record(new HighScoreEntry { Score = 500, WaveReached = 3 });
		board.Record(new HighScoreEntry { Score = 500, WaveReached = 8 });
		var result = store.LoadHighScores("local");
		Assert.Equal(10, result.Count);
		Assert.Equal(8, result[0].WaveReached);
	}

	[Fact]
	public void TwoLeaderboardsShareStorageWithoutMixingSlots()
	{
		var store = new InMemorySaveStorage();
		new Leaderboard(store, "solo").Record(new HighScoreEntry { Score = 600 });
		Assert.Empty(new Leaderboard(store, "coop").Read());
		Assert.Equal(600, Assert.Single(new Leaderboard(store, "solo").Read()).Score);
	}
}

public class StorageRegressionTests
{
	[Theory]
	[InlineData("{\"CurrentWave\":3,\"Players\":[null]}")]
	[InlineData("{\"CurrentWave\":3,\"Players\":[{\"PlayerId\":1}],\"DestroyedBaseBricks\":[[0,0]]}")]
	[InlineData("{\"CurrentWave\":1,\"Players\":[{\"PlayerId\":1}],\"ActiveEnemies\":[null]}")]
	public void InvalidNestedSaveFailsBeforeSceneReload(string content)
	{
		var path = Path.GetTempFileName();
		try
		{
			File.WriteAllText(path, content);
			Assert.Throws<SaveCorruptedException>(() => new JsonSaveStorage().LoadGame(path));
		}
		finally { File.Delete(path); }
	}

	[Fact]
	public void NullRoleReportsDomainError()
	{
		var path = Path.GetTempFileName();
		try
		{
			File.WriteAllText(path, "{\"sniper\":null}");
			Assert.Throws<InvalidLevelDataException>(() => JsonConfigLoader.LoadBalanceConfig(path));
		}
		finally { File.Delete(path); }
	}

	[Theory]
	[InlineData("speed", "1e50")]
	[InlineData("shootCooldown", "1e999")]
	public void RejectOverflowingRoleStats(string field, string overflow)
	{
		var path = Path.GetTempFileName();
		try
		{
			File.WriteAllText(path, "{\"sniper\":{\"" + field + "\":" + overflow + "}}");
			var error = Assert.Throws<InvalidLevelDataException>(() => JsonConfigLoader.LoadBalanceConfig(path));
			Assert.IsType<System.Text.Json.JsonException>(error.InnerException);
		}
		finally { File.Delete(path); }
	}

	[Fact]
	public void RejectOverflowingWaveInterval()
	{
		var path = Path.GetTempFileName();
		try
		{
			var levels = Enumerable.Range(1, 10).Select(wave => new LevelConfig
			{
				Wave = wave, SingleEnemyCount = 1, CoopEnemyCount = 2,
				IsBossWave = wave is 5 or 10, IsFinalBoss = wave == 10
			});
			var json = System.Text.Json.JsonSerializer.Serialize(levels);
			File.WriteAllText(path, json);
			Assert.Equal(10, JsonConfigLoader.LoadLevels(path).Count);
			File.WriteAllText(path, json.Replace("1.25", "1e50"));
			var error = Assert.Throws<InvalidLevelDataException>(() => JsonConfigLoader.LoadLevels(path));
			Assert.IsType<System.Text.Json.JsonException>(error.InnerException);
		}
		finally { File.Delete(path); }
	}

	[Fact]
	public void CoopTimersSurviveDiskRoundTrip()
	{
		var path = Path.GetTempFileName();
		try
		{
			var dto = new SaveGameDTO { CurrentWave = 6, Version = 2, BaseHp = 8, Players = {
				new SavedPlayerDTO { PlayerId = 1, Hp = 2, Cooldown = .35, SkillRemaining = 1.5f, OverdriveRemaining = 4 },
				new SavedPlayerDTO { PlayerId = 2, DownedRemaining = 12, ReviveProgress = 2.2f } } };
			new JsonSaveStorage().SaveGame(dto, path);
			var players = new JsonSaveStorage().LoadGame(path).Players;
			Assert.Equal(.35, players[0].Cooldown, 4);
			Assert.Equal(1.5f, players[0].SkillRemaining, 3);
			Assert.Equal(4f, players[0].OverdriveRemaining, 3);
			Assert.Equal(12f, players[1].DownedRemaining, 3);
			Assert.Equal(2.2f, players[1].ReviveProgress, 3);
			var valid = File.ReadAllText(path);
			foreach (var field in new[] { "Cooldown", "SkillRemaining", "SpawnRemaining", "X" })
			{
				var invalid = System.Text.RegularExpressions.Regex.Replace(
					valid, $"\"{field}\": [0-9.]+", $"\"{field}\": 1e999");
				Assert.NotEqual(valid, invalid);
				File.WriteAllText(path, invalid);
				Assert.Throws<SaveCorruptedException>(() => new JsonSaveStorage().LoadGame(path));
			}
		}
		finally { File.Delete(path); File.Delete(path + ".bak"); }
	}
}
