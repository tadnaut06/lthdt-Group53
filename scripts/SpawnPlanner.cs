using Godot;
using BattleTank.Core.Models;
using System.Collections.Generic;

internal sealed class SpawnPlanner
{
	private readonly RandomNumberGenerator _rng;
	public SpawnPlanner(RandomNumberGenerator rng) => _rng = rng;
	public int Cursor
	{
		get => _spawnIndex;
		set => _spawnIndex = value % _spawnPoints.Count;
	}
	private static readonly Rect2I[] SpawnRegions =
	{
		new(11, 2, 10, 3), new(2, 6, 2, 15), new(21, 2, 9, 3),
		new(6, 6, 9, 6), new(28, 6, 2, 15), new(2, 2, 9, 3), new(17, 6, 9, 6)
	};
	private readonly List<List<Vector2>> _spawnPoints = new();
	private int _spawnIndex = 0;

	public void Rebuild(TileMapLayer map)
	{
		_spawnPoints.Clear();
		int width = MapDesigner.Cols;
		var open = new bool[width * MapDesigner.Rows];
		for (int i = 0; i < open.Length; i++)
		{
			var cell = new Vector2I(i % width, i / width);
			open[i] = MapDesigner.TileAt(map, cell) is CoreTileType.Empty or CoreTileType.Tree;
		}
		var connected = BattleTank.Core.Rules.GridConnectivity.LargestRegion(width, open);
		foreach (var region in SpawnRegions)
		{
			var points = new List<Vector2>();
			_spawnPoints.Add(points);
			for (int x = region.Position.X; x < region.End.X; x++)
			for (int y = region.Position.Y; y < region.End.Y; y++)
			{
				var cell = new Vector2I(x, y);
				if (!connected[y * width + x] || map.GetCellSourceId(cell) != -1) continue;
				int exits = 0;
				foreach (var neighbor in map.GetSurroundingCells(cell))
					if (map.GetCellSourceId(neighbor) == -1) exits++;
				if (exits >= 2) points.Add(map.ToGlobal(map.MapToLocal(cell)));
			}
		}
		_spawnIndex = _rng.RandiRange(0, _spawnPoints.Count - 1);
	}

	public bool TryPickSpawn(SceneTree tree, EagleBase eagle, out Vector2 position)
	{
		position = default;
		var blocked = new List<(Vector2 center, float radius)>();
		foreach (Node2D p in tree.GetNodesInGroup("players"))
			blocked.Add((p.GlobalPosition, 96f));
		foreach (Node2D enemy in tree.GetNodesInGroup("enemies"))
			blocked.Add((enemy.GlobalPosition, 48f));
		foreach (Node2D crate in tree.GetNodesInGroup("supply_crates"))
			blocked.Add((crate.GlobalPosition, 24f));
		if (eagle != null) blocked.Add((eagle.GlobalPosition, 160f));

		for (int i = 0; i < _spawnPoints.Count; i++)
		{
			var points = _spawnPoints[_spawnIndex];
			_spawnIndex = (_spawnIndex + 1) % _spawnPoints.Count;
			int available = 0;
			foreach (var point in points)
			{
				if (blocked.Exists(b => point.DistanceSquaredTo(b.center) < b.radius * b.radius)) continue;
				// Uniform sample without allocating a second list of free cells.
				if (_rng.RandiRange(1, ++available) == 1) position = point;
			}
			if (available > 0) return true;
		}
		return false;
	}
}
