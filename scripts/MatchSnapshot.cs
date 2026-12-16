using BattleTank.Core.Models;
using BattleTank.Core.Rules;
using Godot;

internal static class MatchSnapshot
{
	public static void Capture(SaveGameDTO dto, SceneTree tree, TileMapLayer map)
	{
		foreach (Node node in tree.GetNodesInGroup("players"))
		{
			if (node is not PlayerTank p) continue;
			dto.Players.Add(p.CapturePlayer());
		}

		foreach (Node node in tree.GetNodesInGroup("enemies"))
		{
			if (node is BossTank boss && !boss.IsDefeated)
			{
				dto.Boss = new SavedBossDTO
				{
					X = boss.GlobalPosition.X, Y = boss.GlobalPosition.Y,
					Hp = boss.CurrentHp, MaxHp = boss.MaxHp
				};
				boss.CaptureBehaviour(dto.Boss);
			}
			else if (node is EnemyTank e && e.Hp > 0)
			{
				dto.ActiveEnemies.Add(e.Capture());
			}
		}

		dto.Supplies = new();
		dto.Flights = new();
		foreach (var n in tree.GetNodesInGroup("supply_crates"))
			if (n is SupplyCrate c && !c.IsQueuedForDeletion()) dto.Supplies.Add(c.Capture());
		foreach (var n in tree.GetNodesInGroup("supply_pickups"))
			if (n is SupplyPickup p && !p.IsQueuedForDeletion()) dto.Supplies.Add(p.Capture());
		foreach (var n in tree.GetNodesInGroup("live_flights"))
			if (n is Bullet b && !b.IsQueuedForDeletion()) dto.Flights.Add(b.Capture());

		if (map != null)
		{
			dto.BrickCells = new();
			foreach (var cell in map.GetUsedCellsById(0, Vector2I.Zero))
				dto.BrickCells.Add(cell.Y * MapDesigner.Cols + cell.X);
			foreach (Vector2I cell in MapDesigner.BaseBrickCoords)
			{
				if (map.GetCellSourceId(cell) == -1)
					dto.DestroyedBaseBricks.Add(new[] { cell.X, cell.Y });
			}
		}
	}

	public static void Restore(SaveGameDTO dto, SceneTree tree, TileMapLayer map,
		EagleBase eagle, PackedScene enemyScene, Node parent, RuleEngine rules, int defaultHp)
	{
		if (map != null && dto.BrickCells != null)
		{
			var intact = new System.Collections.Generic.HashSet<int>(dto.BrickCells);
			foreach (var cell in map.GetUsedCellsById(0, Vector2I.Zero))
				if (!intact.Contains(cell.Y * MapDesigner.Cols + cell.X)) map.EraseCell(cell);
		}
		if (map != null && dto.DestroyedBaseBricks != null)
		{
			foreach (int[] c in dto.DestroyedBaseBricks)
			{
				if (c.Length >= 2) map.EraseCell(new Vector2I(c[0], c[1]));
			}
		}

		if (eagle != null)
		{
			int diff = eagle.CurrentHp - dto.BaseHp;
			if (diff > 0) eagle.TakeDamage(diff);
			else if (diff < 0) eagle.Repair(-diff);
		}

		foreach (Node node in tree.GetNodesInGroup("players"))
		{
			if (node is not PlayerTank p) continue;
			var saved = dto.Players.Find(sp => sp.PlayerId == p.PlayerId);
			if (saved != null)
				p.RestorePlayer(saved);
		}

		if (enemyScene != null && dto.ActiveEnemies != null)
		{
			foreach (var se in dto.ActiveEnemies)
			{
				var enemy = enemyScene.Instantiate<EnemyTank>();
				enemy.GlobalPosition = new Vector2(se.X, se.Y);
				enemy.RestoreHealth(se.Hp, se.MaxHp > 0 ? se.MaxHp : defaultHp);
				enemy.Speed = se.Speed;
				enemy.SetAiType(se.AiType);
				enemy.EnemyDied += () => rules.RecordEnemyKill();
				parent.AddChild(enemy);
				if (dto.Version >= 3) enemy.RestoreBehaviour(se);
			}
		}
		foreach (var item in dto.Supplies ?? System.Linq.Enumerable.Empty<SavedSupply>())
		{
			var pos = new Vector2(item.X, item.Y);
			if (item.Crate)
			{
				var crate = new SupplyCrate { Position = pos };
				parent.AddChild(crate);
				crate.Restore(item);
			}
			else
			{
				var pickup = new SupplyPickup { Position = pos, Reward = (SupplyRewardType)item.Reward };
				parent.AddChild(pickup);
				pickup.Restore(item.Remaining);
			}
		}
		if (dto.Flights is { Count: > 0 })
		{
			var scene = GD.Load<PackedScene>("res://scenes/bullet.tscn");
			foreach (var f in dto.Flights) Bullet.Restore(f, parent, scene);
		}
	}
}
