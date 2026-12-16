using System;
using System.Collections.Generic;
using System.IO;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;
using BattleTank.Core.Rules;
using BattleTank.Core.Tests.Fakes;
using Xunit;

namespace BattleTank.Core.Tests;

public class ContractTests
{
	private sealed class BlockedInput : IInputProvider
	{
		public Vec2 GetMoveInput(int playerId) => Vec2.Zero;
		public bool IsShootPressed(int playerId) => throw new InvalidOperationException("Unexpected shot poll");
		public bool IsSkillJustPressed(int playerId) => throw new InvalidOperationException("Unexpected skill poll");
	}

	private sealed class FailingScores : IScoreStorage
	{
		public int Writes { get; private set; }
		public List<HighScoreEntry> LoadHighScores(string path) => throw new IOException("Read failed");
		public void SaveHighScores(List<HighScoreEntry> entries, string path) => Writes++;
	}

	[Fact]
	public void DisabledActionsDoNotConsumeInput()
	{
		var player = new PlayerControls(new BlockedInput(), 1);
		Assert.False(player.Activate(false));
		Assert.False(player.Shoot(0.2));
	}

	[Fact]
	public void ReadFailureCannotOverwriteRankings()
	{
		var scores = new FailingScores();
		var board = new Leaderboard(scores, "rank");

		Assert.Throws<IOException>(() => board.Record(new HighScoreEntry { Score = 99 }));
		Assert.Equal(0, scores.Writes);
	}

	[Fact]
	public void PreviousSlotIsExplicitAndIndependent()
	{
		var store = new InMemorySaveStorage();
		var slot = new SaveSlot(store, "match");
		store.SaveGame(new SaveGameDTO { Score = 12 }, "match.bak");
		Assert.False(slot.Exists);

		slot.Write(new SaveGameDTO { Score = 45 });

		Assert.True(slot.Exists);
		Assert.Equal(12, slot.Read(previous: true).Score);
		Assert.Equal(45, slot.Read().Score);
	}

	[Fact]
	public void CoopRevivalAndWaveResumeTogether()
	{
		var slot = new SaveSlot(new InMemorySaveStorage(), "coop");
		slot.Write(new SaveGameDTO { CurrentWave = 6, Score = 900, Players =
		{
			new SavedPlayerDTO { PlayerId = 1, Hp = 3 },
			new SavedPlayerDTO { PlayerId = 2, Hp = 0, DownedRemaining = 8, ReviveProgress = 1.25f }
		} });
		var data = slot.Read();
		var rules = new RuleEngine();
		rules.RestoreSnapshot(data.CurrentWave, data.Score, 0, 0);
		Assert.False(rules.EvaluateDefeat(false, data.Players.ConvertAll(p => p.Hp > 0)));
		Assert.Equal(1.25f, data.Players[1].ReviveProgress);
		Assert.Equal(6, rules.CurrentWave);
		Assert.Equal(900, rules.Score);
	}

	[Fact]
	public void RestoredScoreContinuesIntoLeaderboard()
	{
		var store = new InMemorySaveStorage();
		var slot = new SaveSlot(store, "game");
		slot.Write(new SaveGameDTO { Score = 130, CurrentWave = 4 });
		var rules = new RuleEngine(new GameBalanceConfig { KillEnemyScore = 25 });
		var saved = slot.Read();
		rules.RestoreSnapshot(saved.CurrentWave, saved.Score, 0, 0);
		rules.RecordEnemyKill();
		var board = new Leaderboard(store, "scores");
		board.Record(new HighScoreEntry { Score = rules.Score, WaveReached = rules.CurrentWave });

		Assert.Equal(155, Assert.Single(board.Read()).Score);
		Assert.Equal(130, slot.Read().Score);
	}
}
