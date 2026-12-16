using Godot;

// Keep the TileSet's atlas coordinates, collision layers and custom data intact.
internal static class ArenaArt
{
	public static void Apply(TileMapLayer map)
	{
		map.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
		var atlas = (TileSetAtlasSource)map.TileSet.GetSource(0);
		if (atlas.Texture is ImageTexture) return;
		using var pixels = Image.CreateEmpty(64, 16, false, Image.Format.Rgba8);
		void Box(int x, int y, int w, int h, string hex) =>
			pixels.FillRect(new Rect2I(x, y, w, h), new Color(hex));

		// Staggered copper masonry.
		Box(0, 0, 16, 16, "#311D27");
		for (int row = 0; row < 4; row++)
		for (int i = 0; i < 16; i++)
		{
			int x = (i + row * 4) % 16;
			if (x % 8 == 7) continue;
			int y = row * 4;
			Box(i, y, 1, 3, (x / 8 + row) % 2 == 0 ? "#AF5333" : "#96422F");
			Box(i, y, 1, 1, x % 8 == 0 ? "#FFB867" : "#DE7841");
		}

		// Beveled gunmetal plates with inset bolts.
		Box(16, 0, 16, 16, "#172335");
		Box(17, 1, 14, 14, "#34465F");
		Box(17, 1, 13, 13, "#8DA6BE");
		Box(18, 2, 12, 12, "#526883");
		Box(20, 4, 8, 8, "#40536C");
		Box(20, 5, 8, 7, "#607994");
		foreach (int x in new[] { 18, 28 })
		foreach (int y in new[] { 2, 12 })
			Box(x, y, 2, 2, "#263850");

		Box(32, 0, 16, 16, "#103B60");
		for (int y = 1; y < 16; y += 5)
		for (int x = 0; x < 16; x++)
		{
			int phase = (x + y * 2) % 16;
			int dy = phase < 5 ? 0 : phase < 11 ? 1 : 2;
			Box(32 + x, y + dy, 1, 1, phase < 4 ? "#63D7E9" : "#1978A2");
		}

		// Sparse edges leave the grid visible through the canopy.
		foreach (var p in new Vector2I[] { new(1, 1), new(8, 0), new(0, 8), new(9, 8), new(5, 5) })
		{
			int x = 48 + p.X, y = p.Y;
			Box(x, y + 1, 7, 6, "#103D39");
			Box(x + 1, y, 5, 5, "#197053");
			Box(x + 1, y + 1, 3, 2, "#40AB71");
			Box(x + 4, y + 3, 2, 2, "#238A5D");
		}
		atlas.Texture = ImageTexture.CreateFromImage(pixels);
	}
}
