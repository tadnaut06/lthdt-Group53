using System.Collections.Generic;
using Godot;

/// <summary>
/// Thiết kế địa hình cho 10 wave của game.
///
/// Bản đồ gồm 32x32 ô (mỗi ô 16px => 512x512 px).
/// Camera2D do HUD căn theo vùng sân 672x672 (ô hiển thị 21px).
/// Ô (0..31, 0..31); Đại Bàng nằm ở ô (15, 28), 2 người chơi đứng hai bên.
///
/// Phân bổ sân đấu:
///   Wave 1-2  : Đồng bằng khai mạc   (mở, ít vật cản - làm quen)
///   Wave 3-4  : Mê cung gạch         (tường so le, buộc di chuyển zíc-zắc)
///   Wave 5    : Đấu trường mini boss (trụ thép, ụ gạch hai bên, giữa sân rộng)
///   Wave 6-7  : Rừng và sông         (sông chắn ngang + 3 cây cầu, rừng che tầm nhìn)
///   Wave 8    : Pháo đài thép        (vành đai thép, hành lang hẹp)
///   Wave 9    : Quần đảo            (kênh dọc, lối ngang lệch nhau)
///   Wave 10   : Đấu trường final boss (2 pháo đài góc, vòng gạch phá được)
/// </summary>
public static class MapDesigner
{
	public const int Cols = 32;
	public const int Rows = 32;
	public const int TileSize = 16;

	/// <summary>Kích thước thế giới tính bằng pixel (dùng cho điểm spawn, boss...).</summary>
	public static readonly Vector2 WorldSize = new(Cols * TileSize, Rows * TileSize);

	// Toạ độ atlas trong tileset.png (custom data "type")
	private static readonly Vector2I Brick = new(0, 0);
	private static readonly Vector2I Steel = new(1, 0);
	private static readonly Vector2I Water = new(2, 0);
	private static readonly Vector2I Tree = new(3, 0);
	internal static BattleTank.Core.Models.CoreTileType TileAt(TileMapLayer map, Vector2I cell)
	{
		if (map.GetCellSourceId(cell) == -1) return BattleTank.Core.Models.CoreTileType.Empty;
		var atlas = map.GetCellAtlasCoords(cell);
		if (atlas == Brick) return BattleTank.Core.Models.CoreTileType.Brick;
		if (atlas == Water) return BattleTank.Core.Models.CoreTileType.Water;
		if (atlas == Tree) return BattleTank.Core.Models.CoreTileType.Tree;
		return BattleTank.Core.Models.CoreTileType.Steel;
	}

	// Ô của Đại Bàng trong main.tscn: tâm ô (15, 28) = px (248, 456)
	private const int BaseX = 15;
	private const int BaseY = 28;

	/// <summary>Các ô gạch đang bảo vệ căn cứ (dùng để hồi phục sau mỗi wave).</summary>
	private static readonly List<Vector2I> GuardCells = new();
	public static IReadOnlyList<Vector2I> BaseBrickCoords { get; } = GuardCells.AsReadOnly();

	public static int ArenaIndexForWave(int wave) => wave switch
	{
		<= 2 => 1,
		3 or 4 => 2,
		5 => 3,
		6 or 7 => 4,
		8 => 5,
		9 => 7,
		_ => 6,
	};

	public static string ArenaName(int wave) => ArenaIndexForWave(wave) switch
	{
		1 => "ĐỒNG BẰNG KHAI MẠC",
		2 => "MÊ CUNG GẠCH",
		3 => "ĐẤU TRƯỜNG MINI BOSS",
		4 => "RỪNG VÀ SÔNG",
		5 => "PHÁO ĐÀI THÉP",
		7 => "QUẦN ĐẢO",
		_ => "ĐẤU TRƯỜNG FINAL BOSS",
	};

	public static void Build(TileMapLayer map, int wave, bool preserveGuard = false, int? arenaIndex = null)
	{
		if (map == null) return;

		var missing = preserveGuard
			? GuardCells.FindAll(c => map.GetCellSourceId(c) == -1)
			: new List<Vector2I>();
		map.Clear();
		GuardCells.Clear();

		Border(map);

		switch (arenaIndex ?? ArenaIndexForWave(wave))
		{
			case 1: OpenField(map); break;
			case 2: BrickMaze(map); break;
			case 3: MiniBossArena(map); break;
			case 4: RiverForest(map); break;
			case 5: SteelFortress(map); break;
			case 7: Islands(map); break;
			default: FinalBossArena(map); break;
		}

		BaseGuard(map);
		ClearSpawnZones(map);
		foreach (var cell in missing) map.EraseCell(cell);
	}

	// Check the full footprint, including positions between two tile centers.
	private static bool Fits(TileMapLayer map, Rect2 bounds, List<Rect2> occupied)
	{
		if (occupied.Exists(r => r.Intersects(bounds))) return false;
		var first = map.LocalToMap(bounds.Position);
		var last = map.LocalToMap(bounds.End - Vector2.One * 0.01f);
		if (first.X < 1 || first.Y < 1 || last.X >= Cols - 1 || last.Y >= Rows - 1) return false;
		for (int x = first.X; x <= last.X; x++)
		for (int y = first.Y; y <= last.Y; y++)
		{
			var c = new Vector2I(x, y);
			if (map.GetCellSourceId(c) != -1 && map.GetCellAtlasCoords(c) != Tree) return false;
		}
		return true;
	}

	public static void ResolveOverlaps(TileMapLayer map)
	{
		if (map == null) return;
		var occupied = new List<Rect2> { new(BaseX * TileSize, BaseY * TileSize, TileSize, TileSize) };
		var bodies = new List<CharacterBody2D>();
		foreach (var node in map.GetTree().GetNodesInGroup("enemies"))
			if (node is BossTank boss) bodies.Add(boss);
		foreach (var node in map.GetTree().GetNodesInGroup("players"))
			if (node is PlayerTank player && !player.IsDead) bodies.Add(player);
		foreach (var node in map.GetTree().GetNodesInGroup("enemies"))
			if (node is EnemyTank enemy) bodies.Add(enemy);

		var displaced = new List<(CharacterBody2D body, Vector2 size)>();
		foreach (var body in bodies)
		{
			var shape = body.GetNode<CollisionShape2D>("CollisionShape2D").Shape;
			var size = shape.GetRect().Size;
			var bounds = new Rect2(map.ToLocal(body.GlobalPosition) - size / 2, size);
			if (Fits(map, bounds, occupied)) occupied.Add(bounds);
			else displaced.Add((body, size));
		}
		foreach (var (body, size) in displaced)
		{
			var origin = map.ToLocal(body.GlobalPosition);
			float best = float.PositiveInfinity;
			var chosen = origin;
			for (int y = 1; y < Rows - 1; y++)
			for (int x = 1; x < Cols - 1; x++)
			{
				var center = map.MapToLocal(new Vector2I(x, y));
				float distance = origin.DistanceSquaredTo(center);
				if (distance >= best || !Fits(map, new Rect2(center - size / 2, size), occupied)) continue;
				best = distance;
				chosen = center;
			}
			body.GlobalPosition = map.ToGlobal(chosen);
			occupied.Add(new Rect2(chosen - size / 2, size));
		}
	}

	// ------------------------------------------------------------------
	// Sân đấu
	// ------------------------------------------------------------------

	private static void OpenField(TileMapLayer map)
	{
		RectMirror(map, 6, 6, 5, 2, Brick);
		RectMirror(map, 3, 9, 2, 2, Tree);
		RectMirror(map, 10, 10, 2, 2, Steel);
		Rect(map, 14, 7, 3, 2, Tree);
		Rect(map, 13, 14, 5, 2, Brick);
		RectMirror(map, 5, 14, 3, 3, Brick);
		RectMirror(map, 9, 18, 3, 2, Tree);
		RectMirror(map, 3, 21, 3, 3, Tree);
		RectMirror(map, 8, 23, 3, 2, Brick);
		Rect(map, 15, 20, 3, 2, Steel);
	}

	private static void BrickMaze(TileMapLayer map)
	{
		// Alternate openings, with a second path along each outside edge.
		Rect(map, 4, 5, 13, 2, Brick);
		Rect(map, 21, 5, 7, 2, Brick);
		Rect(map, 4, 7, 2, 3, Steel);
		Rect(map, 9, 10, 13, 2, Brick);
		Rect(map, 25, 9, 2, 5, Steel);
		Rect(map, 3, 14, 9, 2, Brick);
		Rect(map, 16, 15, 7, 2, Brick);
		Rect(map, 10, 16, 2, 3, Steel);
		Rect(map, 21, 17, 2, 4, Steel);
		Rect(map, 3, 20, 4, 2, Steel);
		Rect(map, 8, 22, 9, 2, Brick);
		Rect(map, 14, 20, 3, 2, Brick);
		Rect(map, 21, 23, 7, 2, Brick);
		RectMirror(map, 6, 17, 2, 2, Tree);
		Rect(map, 18, 6, 2, 3, Tree);
		Rect(map, 4, 24, 2, 2, Tree);
	}

	private static void MiniBossArena(TileMapLayer map)
	{
		// Open central ring with four corner pillars and two satellite bays.
		RectMirror(map, 8, 8, 3, 2, Steel);
		RectMirror(map, 8, 20, 3, 2, Steel);
		RectMirror(map, 4, 10, 2, 9, Brick);
		RectMirror(map, 6, 14, 3, 2, Brick);
		RectMirror(map, 3, 5, 4, 2, Tree);
		RectMirror(map, 3, 22, 3, 3, Tree);
		Rect(map, 13, 18, 5, 2, Brick);
		Rect(map, 13, 23, 5, 1, Steel);
	}

	private static void RiverForest(TileMapLayer map)
	{
		// Three crossings. Overlap the bends so no diagonal gaps open up.
		Rect(map, 1, 14, 4, 3, Water);
		Rect(map, 8, 13, 3, 3, Water);
		Rect(map, 10, 13, 2, 6, Water);
		Rect(map, 12, 16, 2, 3, Water);
		Rect(map, 18, 16, 5, 3, Water);
		Rect(map, 21, 12, 2, 5, Water);
		Rect(map, 26, 14, 5, 3, Water);
		Rect(map, 4, 6, 4, 4, Tree);
		Rect(map, 10, 8, 3, 3, Tree);
		Rect(map, 13, 11, 5, 2, Brick);
		Rect(map, 17, 5, 3, 3, Tree);
		Rect(map, 24, 6, 4, 3, Brick);
		Rect(map, 3, 18, 4, 4, Tree);
		Rect(map, 8, 21, 3, 2, Brick);
		Rect(map, 14, 21, 4, 2, Tree);
		Rect(map, 19, 23, 4, 2, Brick);
		Rect(map, 25, 17, 4, 4, Tree);
		RectMirror(map, 4, 25, 3, 2, Tree);
	}

	private static void SteelFortress(TileMapLayer map)
	{
		RectMirror(map, 4, 6, 8, 2, Steel);
		RectMirror(map, 4, 8, 2, 4, Steel);
		RectMirror(map, 9, 10, 3, 2, Brick);
		Rect(map, 14, 8, 4, 2, Brick);
		Rect(map, 13, 14, 6, 2, Steel);
		Rect(map, 13, 16, 2, 3, Steel);
		Rect(map, 17, 16, 2, 3, Brick);
		RectMirror(map, 3, 15, 6, 2, Steel);
		RectMirror(map, 7, 17, 2, 4, Steel);
		RectMirror(map, 3, 19, 2, 2, Tree);
		RectMirror(map, 10, 22, 4, 2, Brick);
		RectMirror(map, 4, 24, 3, 2, Brick);
		Rect(map, 20, 19, 2, 2, Tree);
	}

	private static void Islands(TileMapLayer map)
	{
		Rect(map, 8, 4, 2, 7, Water);
		Rect(map, 8, 15, 2, 10, Water);
		Rect(map, 22, 5, 2, 11, Water);
		Rect(map, 22, 20, 2, 6, Water);
		Rect(map, 12, 7, 5, 2, Brick);
		Rect(map, 16, 13, 4, 2, Steel);
		Rect(map, 12, 18, 5, 2, Brick);
		Rect(map, 17, 22, 3, 2, Tree);
		RectMirror(map, 4, 7, 2, 3, Tree);
		RectMirror(map, 4, 16, 2, 4, Brick);
		RectMirror(map, 3, 23, 3, 2, Steel);
	}

	private static void FinalBossArena(TileMapLayer map)
	{
		// Broken octagon around an open court, with four independent exits.
		RectMirror(map, 3, 5, 5, 2, Steel);
		RectMirror(map, 3, 7, 2, 2, Steel);
		RectMirror(map, 9, 10, 4, 2, Brick);
		RectMirror(map, 7, 12, 2, 2, Steel);
		RectMirror(map, 7, 17, 2, 2, Steel);
		RectMirror(map, 9, 19, 4, 2, Brick);
		RectMirror(map, 2, 15, 2, 5, Brick);
		RectMirror(map, 5, 23, 4, 2, Steel);
		Rect(map, 14, 15, 4, 2, Brick);
		Rect(map, 13, 23, 5, 1, Brick);
	}

	private static void Rect(TileMapLayer map, int x, int y, int w, int h, Vector2I tile)
	{
		Fill(map, x, y, w, h, tile);
	}

	/// <summary>Vẽ đối xứng trái/phải qua trục giữa bản đồ.</summary>
	private static void RectMirror(TileMapLayer map, int x, int y, int w, int h, Vector2I tile)
	{
		Rect(map, x, y, w, h, tile);
		Rect(map, Cols - x - w, y, w, h, tile);
	}

	private static void ClearRect(TileMapLayer map, int x, int y, int w, int h)
	{
		Fill(map, x, y, w, h, null);
	}

	/// <summary>Đổ/ xoá một vùng ô; tile = null nghĩa là xoá.</summary>
	private static void Fill(TileMapLayer map, int x, int y, int w, int h, Vector2I? tile)
	{
		for (int cx = x; cx < x + w; cx++)
		{
			for (int cy = y; cy < y + h; cy++)
			{
				if (cx < 0 || cx >= Cols || cy < 0 || cy >= Rows) continue;

				var cell = new Vector2I(cx, cy);
				if (tile.HasValue) map.SetCell(cell, 0, tile.Value);
				else map.EraseCell(cell);
			}
		}
	}

	/// <summary>Viền thép ngoài cùng bản đồ.</summary>
	private static void Border(TileMapLayer map)
	{
		Rect(map, 0, 0, Cols, 1, Steel);
		Rect(map, 0, Rows - 1, Cols, 1, Steel);
		Rect(map, 0, 0, 1, Rows, Steel);
		Rect(map, Cols - 1, 0, 1, Rows, Steel);
	}

	/// <summary>Đảm bảo 7 điểm spawn quái luôn thông thoáng, không bị tường đè lên.</summary>
	private static void ClearSpawnZones(TileMapLayer map)
	{
		Vector2I[] spawns =
		{
			new(4, 2), new(10, 2), new(16, 2), new(21, 2), new(27, 2),
			new(2, 12), new(29, 12),
		};

		foreach (Vector2I s in spawns)
		{
			ClearRect(map, s.X - 1, s.Y - 1, 3, 3);
		}
	}

	/// <summary>Vòng gạch bo kín 4 phía bảo vệ Đại Bàng (2 lớp); được ghi lại để hồi phục sau mỗi wave.</summary>
	private static void BaseGuard(TileMapLayer map)
	{
		for (int cx = BaseX - 2; cx <= BaseX + 2; cx++)
		{
			for (int cy = BaseY - 2; cy <= BaseY + 2; cy++)
			{
				if (cx == BaseX && cy == BaseY) continue;

				var cell = new Vector2I(cx, cy);
				map.SetCell(cell, 0, Brick);
				GuardCells.Add(cell);
			}
		}
	}
}
