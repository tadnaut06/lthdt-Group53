using System;
using System.Linq;
using BattleTank.Core.Models;
using Godot;

public partial class CheckpointSmoke : Node
{
	public override async void _Ready()
	{
		try
		{
			if (OS.GetCmdlineUserArgs().Contains("--read-world"))
			{
				await CheckWorld(readOnly: true);
				GetTree().Quit();
				return;
			}
			foreach (int wave in new[] { 0, 4, 5, 10 })
				await Check(wave);
			CheckBalance();
			await CheckSupplies();
			await CheckWorld(writeOnly: OS.GetCmdlineUserArgs().Contains("--write-world"));
			GD.Print("Checkpoint smoke tests passed");
			GetTree().Quit();
		}
		catch (Exception e)
		{
			GD.PrintErr(e);
			GetTree().Quit(1);
		}
	}

	private async System.Threading.Tasks.Task CheckWorld(bool readOnly = false, bool writeOnly = false)
	{
		string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + ".json");
		if (readOnly || writeOnly) path = ProjectSettings.GlobalizePath("res://.godot/world-test.json");
		var store = new BattleTank.Core.Infrastructure.JsonSaveStorage();
		var packed = GD.Load<PackedScene>("res://scenes/main.tscn");
		GameConfig.ModeSelected = true;
		GameConfig.IsSinglePlayer = true;
		var scene = packed.Instantiate();
		AddChild(scene);
		try
		{
			var manager = (WaveManager)GetTree().GetFirstNodeInGroup("wave_manager");
			manager.Call("StartWave", 5);
			manager.Call("SpawnEnemy");
			var map = scene.GetNode<TileMapLayer>("TileMapLayer");
			var brick = map.GetUsedCellsById(0, Vector2I.Zero).First(c => !MapDesigner.BaseBrickCoords.Contains(c));
			map.EraseCell(brick);
			var crate = new SupplyCrate { Position = new Vector2(105, 105) };
			scene.AddChild(crate);
			crate._PhysicsProcess(0.25);
			scene.AddChild(new SupplyPickup { Reward = SupplyRewardType.Overdrive, Position = new Vector2(106, 106) });
			var flight = GD.Load<PackedScene>("res://scenes/bullet.tscn").Instantiate<Bullet>();
			flight.Position = new Vector2(120, 128);
			flight.MaxRange = 150;
			flight.OwnerPlayer = scene.GetNode<PlayerTank>("playertank");
			scene.AddChild(flight);
			flight._PhysicsProcess(0.05);
			var before = new SaveGameDTO { Version = 3, CurrentWave = 5, BaseHp = 10, IsSinglePlayer = true };
			MatchSnapshot.Capture(before, GetTree(), map);
			if (!readOnly) store.SaveGame(before, path);
			if (writeOnly)
			{
				GD.Print("World written");
				return;
			}
			if (readOnly) before = store.LoadGame(path);
			scene.Free();

			GameConfig.PendingLoadSave = store.LoadGame(path);
			scene = packed.Instantiate();
			AddChild(scene);
			var ready = new System.Threading.Tasks.TaskCompletionSource<bool>();
			Callable.From(() => ready.SetResult(true)).CallDeferred();
			await ready.Task;
			map = scene.GetNode<TileMapLayer>("TileMapLayer");
			var after = new SaveGameDTO();
			MatchSnapshot.Capture(after, GetTree(), map);
			static string Json(object value) => System.Text.Json.JsonSerializer.Serialize(value);
			if (map.GetCellSourceId(brick) != -1 || before.Supplies.Count != 2 || before.Flights.Count != 1
				|| before.Boss == null || before.ActiveEnemies.Count == 0
				|| Json(before.Supplies) != Json(after.Supplies) || Json(before.Flights) != Json(after.Flights)
				|| Json(before.Boss) != Json(after.Boss) || Json(before.ActiveEnemies) != Json(after.ActiveEnemies))
				throw new Exception($"World mismatch {Json(before)} vs {Json(after)}");
			GD.Print("World roundtrip passed");
		}
		finally
		{
			if (IsInstanceValid(scene)) scene.Free();
			if (!writeOnly) System.IO.File.Delete(path);
		}
	}

	private void CheckBalance()
	{
		var levels = BattleTank.Core.Infrastructure.JsonConfigLoader.LoadLevels(GameConfig.LevelsPath);
		var packed = GD.Load<PackedScene>("res://scenes/main.tscn");
		foreach (bool solo in new[] { true, false })
		{
			GameConfig.ModeSelected = true;
			GameConfig.PendingLoadSave = null;
			GameConfig.IsSinglePlayer = solo;
			var scene = packed.Instantiate();
			AddChild(scene);
			var manager = (WaveManager)GetTree().GetFirstNodeInGroup("wave_manager");
			foreach (var level in levels.OrderBy(l => l.Wave))
			{
				manager.Call("StartWave", level.Wave);
				var boss = scene.GetChildren().OfType<BossTank>().SingleOrDefault();
				int expected = level.Wave switch { 5 => solo ? 42 : 60, 10 => solo ? 112 : 160, _ => 0 };
				if ((boss?.CurrentHp ?? 0) != expected ||
					manager.EnemiesRemainingToSpawn != (solo ? level.SingleEnemyCount : level.CoopEnemyCount))
					throw new Exception($"Wave setup mismatch {level.Wave}, solo={solo}");
				boss?.Free();
			}
			scene.Free();
		}
		GD.Print("Wave setup passed for both modes");
	}

	private async System.Threading.Tasks.Task CheckSupplies()
	{
		GameConfig.IsSinglePlayer = false;
		GameConfig.PendingLoadSave = null;
		var scene = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate();
		AddChild(scene);
		var p1 = scene.GetNode<PlayerTank>("playertank");
		var p2 = scene.GetNode<PlayerTank>("playertank2");
		var eagle = scene.GetNode<EagleBase>("EagleBase");
		var crate = new SupplyCrate { Position = new Vector2(88, 88) };
		scene.AddChild(crate);
		crate._PhysicsProcess(1.2);
		for (int i = 0; i < 4; i++) crate.Hit(p1);
		var ready = new System.Threading.Tasks.TaskCompletionSource<bool>();
		Callable.From(() => ready.SetResult(true)).CallDeferred();
		await ready.Task;
		scene.GetChildren().OfType<SupplyPickup>().Single().QueueFree();
		eagle.TakeDamage(4);
		foreach (var reward in Enum.GetValues<SupplyRewardType>())
		{
			p1.RestoreFromSave(1, 0, false, p1.GlobalPosition);
			p2.RestoreFromSave(1, 0, false, p2.GlobalPosition);
			int hp = eagle.CurrentHp;
			var item = new SupplyPickup { Reward = reward };
			scene.AddChild(item);
			item.EmitSignal(Area2D.SignalName.BodyEntered, p1);
			item.EmitSignal(Area2D.SignalName.BodyEntered, p2);
			if (p1.CurrentHp != (reward == SupplyRewardType.Heal ? 3 : 1)
				|| p1.CurrentRage != (reward == SupplyRewardType.Rage ? 50 : 0)
				|| eagle.CurrentHp != hp + (reward == SupplyRewardType.RepairBase ? 2 : 0)
				|| p1.OverdriveRemaining != (reward == SupplyRewardType.Overdrive ? 6f : 0f)
				|| p2.CurrentHp != 1 || p2.CurrentRage != 0 || p2.OverdriveRemaining != 0)
				throw new Exception($"Incorrect or duplicate pickup: {reward}");
		}
		var expired = new SupplyPickup { Reward = SupplyRewardType.Rage };
		scene.AddChild(expired);
		expired._PhysicsProcess(18.1);
		expired.EmitSignal(Area2D.SignalName.BodyEntered, p2);
		if (!expired.IsQueuedForDeletion() || p2.CurrentRage != 0) throw new Exception("Expired supply claimed");

		p1.TakeDamage(99);
		var boost = new SupplyPickup { Reward = SupplyRewardType.Overdrive };
		scene.AddChild(boost);
		boost.EmitSignal(Area2D.SignalName.BodyEntered, p1);
		if (!p1.IsDowned || boost.IsQueuedForDeletion()) throw new Exception("Downed player consumed boost");
		boost.EmitSignal(Area2D.SignalName.BodyEntered, p2);
		if (p2.OverdriveRemaining != 6) throw new Exception("Second player missed boost");
		var heal = new SupplyPickup { Reward = SupplyRewardType.Heal };
		scene.AddChild(heal);
		heal.EmitSignal(Area2D.SignalName.BodyEntered, p1);
		if (p1.IsDowned || p1.CurrentHp != 1) throw new Exception("Heal failed to revive");
		p1.AddRage(99);
		p1.AddRage(50);
		p1.Heal(2);
		p1.Heal(2);
		if (p1.CurrentRage != 100 || p1.CurrentHp != p1.MaxHp) throw new Exception("Supply cap exceeded");
		scene.Free();
		GD.Print("Supply tests passed");
	}

	private async System.Threading.Tasks.Task Check(int wave)
	{
		bool waiting = wave < 5;
		var dto = new SaveGameDTO
		{
			Version = 2, CurrentWave = wave, IsIntermission = waiting, IntermissionRemaining = 2,
			IsSinglePlayer = true, BaseHp = 7, Score = 750,
			Players = { new SavedPlayerDTO { PlayerId = 1, Hp = 2, X = 150, Y = 400 } }
		};
		if (!waiting)
		{
			dto.Boss = new SavedBossDTO { Hp = 15, MaxHp = wave == 5 ? 42 : 112, X = 255, Y = 72 };
			dto.ActiveEnemies.Add(new SavedEnemyDTO { Hp = 1, MaxHp = 4, X = 50, Y = 32 });
		}
		GameConfig.PendingLoadSave = dto;
		var scene = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate();
		AddChild(scene);
		// Inspect the scene after deferred restoration, before the first physics tick.
		var restored = new System.Threading.Tasks.TaskCompletionSource<bool>();
		Callable.From(() => restored.SetResult(true)).CallDeferred();
		await restored.Task;
		var manager = (WaveManager)GetTree().GetFirstNodeInGroup("wave_manager");
		manager._Process(0.1);
		if (manager.CurrentWave != wave || manager.State != (waiting ?
			GameState.Intermission : GameState.WaveActive))
			throw new Exception($"Incorrect state at wave {wave}");
		if (!waiting)
		{
			var result = new SaveGameDTO();
			MatchSnapshot.Capture(result, GetTree(), null);
			var enemy = result.ActiveEnemies.Single();
			if (result.Boss?.Hp != 15 || result.Boss.MaxHp != dto.Boss.MaxHp ||
				result.Boss.X != 255 || result.Boss.Y != 72 || enemy.Hp != 1 || enemy.MaxHp != 4)
				throw new Exception($"Wave {wave}: boss {result.Boss?.Hp}/{result.Boss?.MaxHp} at {result.Boss?.X},{result.Boss?.Y}, enemy {enemy.Hp}/{enemy.MaxHp}");
		}
		scene.Free();
	}
}
