using System;
using System.IO;
using BattleTank.Core.Infrastructure;
using BattleTank.Core.Models;
using BattleTank.Core.Rules;
using Xunit;

namespace BattleTank.Core.Tests;

public class CheckpointTests
{
	private static SaveGameDTO RoundTrip(SaveGameDTO dto)
	{
		var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
		try
		{
			dto.Players.Add(new SavedPlayerDTO { PlayerId = 1 });
			var storage = new JsonSaveStorage();
			storage.SaveGame(dto, path);
			return storage.LoadGame(path);
		}
		finally { File.Delete(path); }
	}

	[Theory]
	[InlineData(0)]
	[InlineData(5)]
	public void IntermissionResumesBeforeNextWave(int wave)
	{
		var dto = RoundTrip(new SaveGameDTO { Version = 2, CurrentWave = wave,
			IsIntermission = true, IntermissionRemaining = 1.75f, Score = 500 });
		var rules = new RuleEngine();
		rules.RestoreSnapshot(dto.CurrentWave, dto.Score, 0, 0, dto.IsIntermission);
		Assert.Equal(CoreGameState.Intermission, rules.State);
		Assert.Equal(1.75f, dto.IntermissionRemaining);
		rules.BeginWave(rules.CurrentWave + 1);
		Assert.Equal(wave + 1, rules.CurrentWave);
		Assert.Equal(500, rules.Score);
	}

	[Theory]
	[InlineData(5)]
	[InlineData(10)]
	public void BossAndEnemyKeepSeparateCurrentAndMaxHealth(int wave)
	{
		var dto = RoundTrip(new SaveGameDTO { Version = 2, CurrentWave = wave,
			Boss = new SavedBossDTO { Hp = 17, MaxHp = 60, X = 25, Y = 88 },
			ActiveEnemies = { new SavedEnemyDTO { Hp = 1, MaxHp = 4 } } });
		Assert.Equal((17, 60, 25f, 88f), (dto.Boss.Hp, dto.Boss.MaxHp, dto.Boss.X, dto.Boss.Y));
		var enemy = Assert.Single(dto.ActiveEnemies);
		Assert.Equal((1, 4), (enemy.Hp, enemy.MaxHp));
	}

	[Fact]
	public void LegacyEmptyWaveDoesNotSkipLiveBoss()
	{
		Assert.True(RoundTrip(new SaveGameDTO { CurrentWave = 3 }).IsIntermission);
		Assert.False(RoundTrip(new SaveGameDTO { CurrentWave = 5 }).IsIntermission);
	}

	[Fact]
	public void IntervalUsesLevelOrFallback()
	{
		Assert.Equal(.95f, RuleEngine.SpawnDelay(new LevelConfig { SpawnInterval = .95f }, 1.25f));
		Assert.Equal(1.25f, RuleEngine.SpawnDelay(new LevelConfig { SpawnInterval = 0 }, 1.25f));
		Assert.Equal(1.25f, RuleEngine.SpawnDelay(null, 1.25f));
	}
}
