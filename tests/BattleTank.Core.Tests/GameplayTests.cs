using System;
using System.IO;
using BattleTank.Core.AI;
using BattleTank.Core.Entities;
using BattleTank.Core.Exceptions;
using BattleTank.Core.Infrastructure;
using BattleTank.Core.Models;
using BattleTank.Core.Rules;
using BattleTank.Core.Tests.Fakes;
using Xunit;

namespace BattleTank.Core.Tests;

public sealed class GameplayTests
{
	[Theory]
	[InlineData(3, "000010000", "000010000")]
	[InlineData(5, "110110001100011", "000110001100011")]
	[InlineData(4, "1111000111111000", "1111000111111000")]
	[InlineData(1, "11011101", "00011100")]
	public void LargestRegionKeepsExactlyTheReachableCells(int width, string grid, string expected)
	{
		var open = Array.ConvertAll(grid.ToCharArray(), c => c == '1');
		var region = GridConnectivity.LargestRegion(width, open);
		Assert.Equal(expected, new string(Array.ConvertAll(region, cell => cell ? '1' : '0')));
		Assert.Equal(grid, new string(Array.ConvertAll(open, cell => cell ? '1' : '0')));
	}

	[Fact]
	public void MovementAndActionsStayWithTheirPlayer()
	{
		var keyboard = new FakeInputProvider { MoveInputs = { [2] = Vec2.Left }, ShootInputs = { [2] = true } };
		var p1 = new PlayerControls(keyboard, 1);
		var p2 = new PlayerControls(keyboard, 2);

		Assert.Equal(Vec2.Zero, p1.Move());
		Assert.False(p1.Shoot(0));
		Assert.Equal(Vec2.Left, p2.Move());
		Assert.True(p2.Shoot(0));
	}

	[Fact]
	public void DiagonalAimHasUnitLength()
	{
		var keyboard = new FakeInputProvider { MoveInputs = { [1] = new Vec2(1, 1) } };
		var controls = new PlayerControls(keyboard, 1);

		var length = controls.Move().Length();

		Assert.Equal(1f, length, 5);
	}

	[Fact]
	public void CooldownAndSkillReadinessGateCommands()
	{
		var keyboard = new FakeInputProvider { ShootInputs = { [1] = true }, SkillInputs = { [1] = true } };
		var controls = new PlayerControls(keyboard, 1);

		Assert.False(controls.Shoot(0.001));
		Assert.True(controls.Shoot(0));
		Assert.False(controls.Activate(false));
		Assert.True(controls.Activate(true));
	}

	[Fact]
	public void SpawnSearchCannotWrapAcrossRows()
	{
		bool[] map = { false, false, true, true, true, false };
		var region = GridConnectivity.LargestRegion(3, map);
		Assert.Equal(new[] { false, false, false, true, true, false }, region);
	}

	[Fact]
	public void RegionTieIsStableAndIgnoresDiagonalContact()
	{
		bool[] map = { true, false, false, true };
		var region = GridConnectivity.LargestRegion(2, map);
		Assert.Equal(new[] { true, false, false, false }, region);
	}

	[Fact]
	public void SealedMapHasNoCandidates()
	{
		var region = GridConnectivity.LargestRegion(2, new bool[4]);
		Assert.DoesNotContain(true, region);
	}

	[Fact]
	public void PartialGridRowIsRejected()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => GridConnectivity.LargestRegion(2, new bool[3]));
	}

	[Fact]
	public void SentinelChangesBehaviourAtBoundary()
	{
		var ai = EnemyAIFactory.Create(EnemyAIType.Sentinel);
		Vec2 Pick(float distance) => ai.ChooseDirection(Vec2.Zero, Vec2.Down, new Vec2(distance, 0),
			new Vec2(120, 0), new[] { true, true, true, true }, 0);
		Assert.Equal(Vec2.Left, Pick(71.99f));
		Assert.Equal(Vec2.Right, Pick(72f));
	}

	[Fact]
	public void AllStrategiesHonorTheOnlyFreeDirectionWithoutPlayer()
	{
		foreach (var type in Enum.GetValues<EnemyAIType>())
		{
			var ai = EnemyAIFactory.Create(type);
			var move = ai.ChooseDirection(Vec2.Zero, Vec2.Down, null, Vec2.Down,
				new[] { true, false, false, false }, 0);
			Assert.Equal(Vec2.Up, move);
		}
	}

	[Fact]
	public void RestoredFlightKeepsRemainingRange()
	{
		var b = new BulletCore();
		b.Reset(Vec2.Zero, Vec2.Up, 10, 1, 20, true);
		b.RestoreDistance(19);
		b.Step(0.2f);
		Assert.False(b.Active);
		Assert.Throws<ArgumentOutOfRangeException>(() => b.RestoreDistance(-1));
	}
}

public sealed class WorldStorageTests : IDisposable
{
	private readonly string _path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
	private readonly JsonSaveStorage _storage = new();
	private static SaveGameDTO Snapshot() => new()
	{
		Version = 3, CurrentWave = 5, RandomState = ulong.MaxValue,
		Players = { new SavedPlayerDTO { PlayerId = 1, Hp = 2 } },
		BrickCells = new() { 0, 1023 },
		Supplies = new() { new SavedSupply { Reward = 3, Remaining = 12 } },
		Flights = new() { new SavedFlight { Speed = 40, Damage = 1, Distance = 19, Range = 20 } }
	};

	[Fact]
	public void SavingTwiceKeepsBothRevisions()
	{
		var state = Snapshot();
		_storage.SaveGame(state, _path);
		state.Score = 100;
		_storage.SaveGame(state, _path);
		Assert.Equal(0, _storage.LoadGame(_path + ".bak").Score);
		var result = _storage.LoadGame(_path);
		Assert.Equal(100, result.Score);
		Assert.Equal(ulong.MaxValue, result.RandomState);
		Assert.Equal(19f, Assert.Single(result.Flights).Distance);
		Assert.Equal(3, Assert.Single(result.Supplies).Reward);
		Assert.Equal(state.BrickCells, result.BrickCells);
	}

	[Theory]
	[InlineData("brick")]
	[InlineData("flight")]
	[InlineData("supply")]
	[InlineData("missing")]
	public void RejectBrokenWorldBeforeEnteringScene(string field)
	{
		var state = Snapshot();
		switch (field)
		{
			case "brick": state.BrickCells.Add(1024); break;
			case "flight": state.Flights[0].Distance = 20; break;
			case "supply": state.Supplies[0].Reward = 4; break;
			case "missing": state.Supplies = null; break;
		}
		_storage.SaveGame(state, _path);
		Assert.Throws<SaveCorruptedException>(() => _storage.LoadGame(_path));
	}

	[Fact]
	public void CorruptPrimaryStillAllowsExplicitBackupRecovery()
	{
		var slot = new SaveSlot(_storage, _path);
		var state = Snapshot();
		state.Score = 450;
		slot.Write(state);
		state.Score = 850;
		slot.Write(state);
		File.WriteAllText(_path, "{");

		Assert.Throws<SaveCorruptedException>(() => slot.Read());
		Assert.Equal(450, slot.Read(previous: true).Score);
		Assert.Equal("{", File.ReadAllText(_path));

		// Saving after recovery must not rotate corrupt JSON into the last good backup.
		var restored = slot.Read(previous: true);
		restored.Score = 900;
		slot.Write(restored);
		Assert.Equal(900, slot.Read().Score);
		Assert.Equal(450, slot.Read(previous: true).Score);
		restored.Score = 950;
		slot.Write(restored);
		Assert.Equal(900, slot.Read(previous: true).Score);
	}

	[Theory]
	[InlineData("party")]
	[InlineData("timer")]
	[InlineData("role")]
	[InlineData("boss")]
	public void InconsistentCheckpointIsRejected(string defect)
	{
		var state = Snapshot();
		switch (defect)
		{
			case "party": state.Players[0].PlayerId = 2; break;
			case "timer": state.ElapsedSeconds = -1; break;
			case "role": state.Player1Role = (CoreTankRole)777; break;
			case "boss": state.CurrentWave = 3; state.Boss = new SavedBossDTO { Hp = 1, MaxHp = 3 }; break;
		}
		_storage.SaveGame(state, _path);
		Assert.Throws<SaveCorruptedException>(() => _storage.LoadGame(_path));
	}

	public void Dispose()
	{
		File.Delete(_path);
		File.Delete(_path + ".bak");
	}
}
