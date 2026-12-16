using System;
using System.Collections.Generic;
using System.IO;
using BattleTank.Core.AI;
using BattleTank.Core.Entities;
using BattleTank.Core.Exceptions;
using BattleTank.Core.Infrastructure;
using BattleTank.Core.Models;
using BattleTank.Core.Rules;
using Xunit;

namespace BattleTank.Core.Tests
{
	public class IntegrationAndRegressionTests
	{
		[Fact]
		public void JsonSaveStorage_RoundTrip_RestoresFullGameState()
		{
			string tempPath = Path.Combine(Path.GetTempPath(), $"bt_save_{Guid.NewGuid():N}.json");
			try
			{
				var storage = new JsonSaveStorage();
				var dto = new SaveGameDTO
				{
					IsSinglePlayer = true,
					Player1Role = CoreTankRole.Sniper,
					CurrentWave = 6,
					EnemiesRemainingToSpawn = 7,
					BaseHp = 8,
					Score = 1450,
					TotalKills = 12,
					BossesDefeated = 1,
					ElapsedSeconds = 185.5f,
					Players = new List<SavedPlayerDTO>
					{
						new() { PlayerId = 1, Role = CoreTankRole.Sniper, Hp = 2, Rage = 75, X = 200, Y = 400, IsDead = false }
					},
					ActiveEnemies = new List<SavedEnemyDTO>
					{
						new() { X = 120, Y = 80, Hp = 3, Speed = 53f, AiType = EnemyAIType.PlayerChaser }
					}
				};

				storage.SaveGame(dto, tempPath);
				var loaded = storage.LoadGame(tempPath);

				Assert.Equal(6, loaded.CurrentWave);
				Assert.Equal(1450, loaded.Score);
				Assert.Equal(8, loaded.BaseHp);
				Assert.Single(loaded.Players);
				Assert.Equal(75, loaded.Players[0].Rage);
				Assert.Single(loaded.ActiveEnemies);
				Assert.Equal(EnemyAIType.PlayerChaser, loaded.ActiveEnemies[0].AiType);
			}
			finally
			{
				if (File.Exists(tempPath)) File.Delete(tempPath);
			}
		}

		[Fact]
		public void JsonSaveStorage_CorruptJson_ThrowsSaveCorruptedException()
		{
			string tempPath = Path.Combine(Path.GetTempPath(), $"bt_corrupt_{Guid.NewGuid():N}.json");
			try
			{
				File.WriteAllText(tempPath, "{ invalid json !!!");
				var storage = new JsonSaveStorage();
				Assert.Throws<SaveCorruptedException>(() => storage.LoadGame(tempPath));
			}
			finally
			{
				if (File.Exists(tempPath)) File.Delete(tempPath);
			}
		}

		[Fact]
		public void JsonConfigLoader_InvalidLevels_ThrowsInvalidLevelDataException()
		{
			string tempPath = Path.Combine(Path.GetTempPath(), $"bt_badlv_{Guid.NewGuid():N}.json");
			try
			{
				File.WriteAllText(tempPath, "[{\"wave\": 0, \"arenaIndex\": 1, \"coopEnemyCount\": 0, \"singleEnemyCount\": 0}]");
				Assert.Throws<InvalidLevelDataException>(() => JsonConfigLoader.LoadLevels(tempPath));
			}
			finally
			{
				if (File.Exists(tempPath)) File.Delete(tempPath);
			}
		}

		[Fact]
		public void JsonSaveStorage_HighScores_SortsTopDescending()
		{
			string tempPath = Path.Combine(Path.GetTempPath(), $"bt_hs_{Guid.NewGuid():N}.json");
			try
			{
				var storage = new JsonSaveStorage();
				storage.SaveHighScores(new List<HighScoreEntry>
				{
					new() { Mode = "SINGLE", Score = 500, WaveReached = 3 },
					new() { Mode = "CO-OP", Score = 3200, WaveReached = 10, Victory = true },
					new() { Mode = "SINGLE", Score = 1800, WaveReached = 6 }
				}, tempPath);

				var loaded = storage.LoadHighScores(tempPath);
				Assert.Equal(3, loaded.Count);
				Assert.Equal(3200, loaded[0].Score);
				Assert.Equal(1800, loaded[1].Score);
			}
			finally
			{
				if (File.Exists(tempPath)) File.Delete(tempPath);
			}
		}

		[Fact]
		public void RuleEngine_DefeatAndVictoryFlow_EvaluatesCorrectly()
		{
			var engine = new RuleEngine();
			engine.StartMatch();
			engine.BeginWave(10);
			engine.RecordEnemyKill();
			engine.RecordBossDefeated();

			Assert.True(engine.EvaluateVictory(enemiesRemainingToSpawn: 0, activeEnemies: 0));
			Assert.Equal(CoreGameState.Victory, engine.State);
			Assert.Equal(1100, engine.Score);
			int lateEvents = 0;
			engine.StateChanged += _ => lateEvents++;
			Assert.False(engine.EvaluateDefeat(true, new[] { false }));
			Assert.False(engine.EvaluateVictory(0, 0));
			Assert.Equal(CoreGameState.Victory, engine.State);
			Assert.Equal(0, lateEvents);

			engine.StartMatch();
			engine.BeginWave(10);
			Assert.True(engine.EvaluateDefeat(baseDestroyed: true, new[] { true, true }));
			Assert.False(engine.EvaluateVictory(0, 0));
			Assert.False(engine.EvaluateDefeat(true, new[] { true, true }));
			Assert.Equal(CoreGameState.GameOver, engine.State);
		}

		[Fact]
		public void Observer_UnsubscribeOnDestroy_DoesNotThrowNullRef()
		{
			var baseCore = new BaseCore(10, new Vec2(248, 456));
			int notifications = 0;
			void Handler(int hp, int max) => notifications++;

			baseCore.HpChanged += Handler;
			baseCore.TakeDamage(1);
			Assert.Equal(1, notifications);

			baseCore.HpChanged -= Handler;
			baseCore.TakeDamage(1);
			Assert.Equal(1, notifications);
		}
	}
}
