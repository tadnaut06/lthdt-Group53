using System.Collections.Generic;
using Godot;

/// <summary>
/// Thiết kế địa hình cho 10 wave của game.
///
/// Bản đồ gồm 32x32 ô (mỗi ô 16px => 512x512 px).
/// Camera2D trong main.tscn zoom 1.5625 để vừa khung hình 800x800 (ô hiển thị 25px).
/// Ô (0..31, 0..31); Đại Bàng nằm ở ô (15, 28), 2 người chơi đứng hai bên.
///
/// Phân bổ sân đấu:
///   Wave 1-2  : Đồng bằng khai mạc   (mở, ít vật cản - làm quen)
///   Wave 3-4  : Mê cung gạch         (tường so le, buộc di chuyển zíc-zắc)
///   Wave 5    : Đấu trường mini boss (trụ thép, ụ gạch hai bên, giữa sân rộng)
///   Wave 6-7  : Rừng và sông         (sông chắn ngang + 3 cây cầu, rừng che tầm nhìn)
///   Wave 8-9  : Pháo đài thép        (vành đai thép, hành lang hẹp)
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

	// Ô của Đại Bàng trong main.tscn: tâm ô (15, 28) = px (248, 456)
	private const int BaseX = 15;
	private const int BaseY = 28;

	/// <summary>Các ô gạch đang bảo vệ căn cứ (dùng để hồi phục sau mỗi wave).</summary>
	public static readonly List<Vector2I> BaseBrickCoords = new();

	public static int ArenaIndexForWave(int wave) => wave switch
	{
		<= 2 => 1,
		3 or 4 => 2,
		5 => 3,
		6 or 7 => 4,
		8 or 9 => 5,
		_ => 6,
	};

	public static string ArenaName(int wave) => ArenaIndexForWave(wave) switch
	{
		1 => "ĐỒNG BẰNG KHAI MẠC",
		2 => "MÊ CUNG GẠCH",
		3 => "ĐẤU TRƯỜNG MINI BOSS",
		4 => "RỪNG VÀ SÔNG",
		5 => "PHÁO ĐÀI THÉP",
		_ => "ĐẤU TRƯỜNG FINAL BOSS",
	};

	public static void Build(TileMapLayer map, int wave)
	{
		if (map == null) return;

		map.Clear();
		BaseBrickCoords.Clear();

		Border(map);

		switch (ArenaIndexForWave(wave))
		{
			case 1: OpenField(map); break;
			case 2: BrickMaze(map); break;
			case 3: MiniBossArena(map); break;
			case 4: RiverForest(map); break;
			case 5: SteelFortress(map); break;
			default: FinalBossArena(map); break;
		}

		BaseGuard(map);
		ClearSpawnZones(map);
		CarveAroundPlayers(map);
	}

	// ------------------------------------------------------------------
	// Sân đấu
	// ------------------------------------------------------------------

	/// <summary>Wave 1-2: đồng bằng mở, cụm gạch, trụ thép và lùm cây che tầm nhìn.</summary>
	private static void OpenField(TileMapLayer map)
	{
		RectMirror(map, 8, 6, 4, 3, Brick);    // 8..11  | 20..23
		RectMirror(map, 2, 6, 2, 3, Brick);    // ụ gạch hai bên
		RectMirror(map, 4, 9, 2, 2, Steel);    // 4..5   | 25..26
		RectMirror(map, 12, 9, 2, 2, Steel);   // 12..13 | 17..18
		RectMirror(map, 6, 13, 2, 4, Brick);   // cột gạch dọc dày 2 ô
		RectMirror(map, 14, 13, 2, 2, Brick);  // ụ gạch trung tâm
		RectMirror(map, 9, 17, 3, 2, Brick);   // 9..11  | 20..22
		RectMirror(map, 12, 21, 3, 2, Brick);  // chừa lối giữa về căn cứ
		RectMirror(map, 3, 20, 3, 4, Tree);    // lùm cây hai bên
		RectMirror(map, 7, 24, 2, 2, Tree);
	}

	/// <summary>Wave 3-4: mê cung gạch so le, lối đi đổi hướng liên tục.</summary>
	private static void BrickMaze(TileMapLayer map)
	{
		// Hành lang biên cột 1..3 luôn thông (điểm spawn hai sườn nằm ở đó)
		RectMirror(map, 4, 5, 10, 2, Brick);   // 4..13  | 18..27
		RectMirror(map, 7, 9, 7, 2, Brick);    // 7..13  | 18..24
		RectMirror(map, 4, 13, 10, 2, Brick);  // 4..13  | 18..27
		RectMirror(map, 7, 17, 7, 2, Brick);   // 7..13  | 18..24
		RectMirror(map, 4, 21, 9, 2, Brick);   // 4..12  | 19..27

		RectMirror(map, 9, 3, 2, 2, Steel);
		RectMirror(map, 11, 7, 2, 2, Steel);
		RectMirror(map, 10, 15, 2, 2, Steel);
		RectMirror(map, 11, 19, 2, 2, Steel);

		RectMirror(map, 2, 16, 2, 2, Tree);
		RectMirror(map, 2, 23, 2, 2, Tree);
		RectMirror(map, 8, 24, 2, 2, Tree);
	}

	/// <summary>Wave 5: đấu trường mini boss - giữa sân rộng, trụ thép và ụ gạch phá được.</summary>
	private static void MiniBossArena(TileMapLayer map)
	{
		RectMirror(map, 7, 8, 2, 2, Steel);   // 7..8   | 22..23
		RectMirror(map, 7, 20, 2, 2, Steel);

		RectMirror(map, 10, 6, 2, 2, Brick);   // ụ gạch phía trên
		RectMirror(map, 10, 12, 4, 2, Brick);  // chừa lối giữa cho boss
		RectMirror(map, 10, 20, 4, 2, Brick);

		RectMirror(map, 3, 10, 2, 5, Brick);   // hành lang gạch dày hai bên để né đạn boss
		RectMirror(map, 3, 17, 2, 4, Brick);

		RectMirror(map, 5, 15, 2, 2, Tree);    // lùm cây che tầm nhìn
		RectMirror(map, 5, 3, 2, 2, Tree);

		// Khiên thép chắn đạn trực diện trước căn cứ (căn giữa 13..17 khớp với BaseGuard)
		Rect(map, 13, 24, 5, 1, Steel);
	}

	/// <summary>Wave 6-7: sông chắn ngang với 3 cây cầu, rừng rậm che tầm nhìn.</summary>
	private static void RiverForest(TileMapLayer map)
	{
		// Dòng sông (nước có va chạm - chỉ qua được bằng cầu)
		Rect(map, 1, 15, 30, 3, Water);
		ClearRect(map, 5, 15, 4, 3);
		ClearRect(map, 14, 15, 4, 3);
		ClearRect(map, 23, 15, 4, 3);

		// Bờ gạch dày hai bên mỗi cây cầu
		RectMirror(map, 3, 15, 2, 3, Brick);
		RectMirror(map, 12, 15, 2, 3, Brick);

		// Ụ gạch chiến thuật phía trên sông
		RectMirror(map, 7, 10, 3, 2, Brick);

		// Rừng phía trên (không va chạm, chỉ che tầm nhìn)
		RectMirror(map, 2, 5, 4, 4, Tree);
		RectMirror(map, 10, 7, 3, 3, Tree);
		RectMirror(map, 8, 3, 2, 2, Tree);

		// Rừng phía dưới
		RectMirror(map, 2, 20, 4, 4, Tree);
		RectMirror(map, 11, 21, 3, 3, Tree);

		// Tường gạch dày chắn trước căn cứ
		RectMirror(map, 8, 25, 4, 2, Brick);
	}

	/// <summary>Wave 8-9: pháo đài thép, vành đai trên và hành lang hẹp dẫn về căn cứ.</summary>
	private static void SteelFortress(TileMapLayer map)
	{
		// Vành đai thép dày phía trên, chỉ chừa một cửa giữa
		RectMirror(map, 4, 6, 10, 2, Steel);   // 4..13 | 18..27
		RectMirror(map, 4, 8, 2, 5, Steel);
		RectMirror(map, 6, 8, 3, 3, Brick);    // ổ gạch trong pháo đài

		// Tường giữa sân
		RectMirror(map, 9, 14, 5, 2, Steel);   // 9..13 | 18..22

		// Hành lang biên
		RectMirror(map, 2, 14, 2, 4, Steel);

		// Vật cản chiến thuật nửa dưới
		RectMirror(map, 11, 20, 3, 2, Brick);
		RectMirror(map, 6, 24, 3, 2, Brick);
		RectMirror(map, 2, 22, 2, 2, Steel);
	}

	/// <summary>Wave 10: đấu trường final boss - 2 pháo đài góc, vòng gạch phá được.</summary>
	private static void FinalBossArena(TileMapLayer map)
	{
		// Pháo đài chữ L dày ở 2 góc trên
		RectMirror(map, 3, 4, 5, 2, Steel);   // 3..7 | 24..28
		RectMirror(map, 3, 6, 2, 4, Steel);

		// Vòng gạch phá được quanh trung tâm (nơi boss đứng)
		RectMirror(map, 10, 10, 4, 3, Brick);  // 10..13 | 18..21
		RectMirror(map, 10, 17, 4, 3, Brick);

		// Hành lang thép hai bên
		RectMirror(map, 2, 13, 2, 4, Steel);
		RectMirror(map, 8, 20, 3, 2, Steel);

		// Đảo gạch nhỏ & khiên thép chắn đạn trực diện trước căn cứ (căn giữa 13..17)
		RectMirror(map, 14, 4, 2, 2, Brick);
		RectMirror(map, 13, 22, 2, 2, Brick);
		RectMirror(map, 6, 24, 2, 2, Brick);
		Rect(map, 13, 24, 5, 1, Steel);
	}

	// ------------------------------------------------------------------
	// Hàm dựng hình
	// ------------------------------------------------------------------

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
				BaseBrickCoords.Add(cell);
			}
		}
	}

	/// <summary>
	/// Xoá các ô vật cản đè lên người chơi (địa hình đổi giữa các wave
	/// nên phải chắc chắn không ai bị kẹt trong tường).
	/// </summary>
	private static void CarveAroundPlayers(TileMapLayer map)
	{
		var tree = map.GetTree();
		if (tree == null) return;

		const float half = 7f;
		foreach (Node node in tree.GetNodesInGroup("players"))
		{
			if (node is not Node2D body) continue;

			Vector2 pos = body.GlobalPosition;
			for (int sx = -1; sx <= 1; sx += 2)
			{
				for (int sy = -1; sy <= 1; sy += 2)
				{
					Vector2 corner = pos + new Vector2(half * sx, half * sy);
					map.EraseCell(map.LocalToMap(map.ToLocal(corner)));
				}
			}
		}
	}
}
