using Godot;

public partial class UiArenaGrid : Control
{
	public override void _Draw()
	{
		DrawRect(new Rect2(Vector2.Zero, Size), new Color("#0D111B"));
		var line = new Color(new Color("#3B4459"), 0.16f);
		for (int i = 1; i < 32; i++)
		{
			float x = i * Size.X / 32f;
			float y = i * Size.Y / 32f;
			DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), line);
			DrawLine(new Vector2(0, y), new Vector2(Size.X, y), line);
		}
	}
}

public partial class UiPlayersIcon : Control
{
	public bool Solo { get; init; }
	public Color Ink { get; init; }

	public override void _Draw()
	{
		void Person(float x)
		{
			DrawCircle(new Vector2(x, 9), 4, Ink);
			DrawRect(new Rect2(x - 6, 15, 12, 7), Ink);
			DrawRect(new Rect2(x - 4, 13, 8, 3), Ink);
		}
		if (Solo) Person(17);
		else { Person(10); Person(24); }
	}
}

/// <summary>
/// Backdrop cho các màn hình menu: nền navy tối, lưới tactical 25px, vòng radar và scanline.
/// Vẽ hoàn toàn bằng _Draw() để không cần thêm asset.
/// </summary>
public partial class UiTacticalBackground : Control
{
	private static readonly Color BgColor = new("#070A11");
	private static readonly Color GridColor = new(0.949f, 0.749f, 0.22f, 0.05f);
	private static readonly Color RingGold = new(0.949f, 0.749f, 0.22f, 0.06f);
	private static readonly Color RingCyan = new(0.302f, 0.722f, 1f, 0.05f);
	private static readonly Color ScanColor = new(0.031f, 0.039f, 0.071f, 0.22f);

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		AnchorLeft = 0f;
		AnchorTop = 0f;
		AnchorRight = 1f;
		AnchorBottom = 1f;
		OffsetLeft = 0f;
		OffsetTop = 0f;
		OffsetRight = 0f;
		OffsetBottom = 0f;
		Resized += QueueRedraw;
	}

	public override void _Draw()
	{
		Vector2 size = Size;
		if (size.X <= 0f || size.Y <= 0f) return;

		DrawRect(new Rect2(Vector2.Zero, size), BgColor);

		// Subtle top-blue / bottom-gold ambient glow (stacked translucent circles)
		Vector2 topCenter = new(size.X * 0.5f, 0f);
		for (int i = 0; i < 7; i++)
		{
			DrawCircle(topCenter, 260f - i * 34f, new Color(0.302f, 0.722f, 1f, 0.012f));
		}
		Vector2 bottomCenter = new(size.X * 0.5f, size.Y);
		for (int i = 0; i < 7; i++)
		{
			DrawCircle(bottomCenter, 260f - i * 34f, new Color(0.949f, 0.749f, 0.22f, 0.012f));
		}

		// Tactical grid (25px)
		const float grid = 25f;
		for (float x = grid; x < size.X; x += grid)
			DrawLine(new Vector2(x, 0f), new Vector2(x, size.Y), GridColor, 1f);
		for (float y = grid; y < size.Y; y += grid)
			DrawLine(new Vector2(0f, y), new Vector2(size.X, y), GridColor, 1f);

		// Radar rings + crosshair
		Vector2 c = size * 0.5f;
		DrawArc(c, 330f, 0f, Mathf.Tau, 96, RingGold, 1.2f);
		DrawArc(c, 250f, 0f, Mathf.Tau, 96, RingGold, 1.2f);
		DrawArc(c, 170f, 0f, Mathf.Tau, 96, RingCyan, 1.2f);
		DrawLine(new Vector2(c.X, 20f), new Vector2(c.X, size.Y - 20f), new Color(0.949f, 0.749f, 0.22f, 0.035f), 1f);
		DrawLine(new Vector2(20f, c.Y), new Vector2(size.X - 20f, c.Y), new Color(0.949f, 0.749f, 0.22f, 0.035f), 1f);

		// Scanlines
		for (float y = 0f; y < size.Y; y += 4f)
			DrawRect(new Rect2(0f, y + 2f, size.X, 1f), ScanColor);
	}
}

/// <summary>Golden eagle emblem pixel-art (18x18 design grid, drawn at 4px cells = 72x72).</summary>
public partial class UiEagleEmblem : Control
{
	private static readonly Color Primary = new("#F2BF38");
	private static readonly Color Light = new("#FFDF99");
	private static readonly Color Mid = new("#D4A41A");
	private static readonly Color Dark = new("#1A1400");
	private static readonly Color Amber = new("#FF9933");

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		CustomMinimumSize = new Vector2(72, 72);
		Resized += QueueRedraw;
	}

	public override void _Draw()
	{
		float cell = Mathf.Min(Size.X, Size.Y) / 18f;
		Vector2 origin = (Size - new Vector2(cell * 18f, cell * 18f)) * 0.5f;
		Paint(this, origin, cell);
	}

	public static void Paint(CanvasItem canvas, Vector2 origin, float cell)
	{
		void Px(float x, float y, float w, float h, Color c)
		{
			canvas.DrawRect(new Rect2(origin.X + x * cell, origin.Y + y * cell, w * cell, h * cell), c);
		}

		Px(7, 1, 4, 2, Primary);
		Px(6, 3, 6, 2, Light);
		Px(8, 3, 1, 1, Dark);
		Px(1, 4, 4, 2, Primary);
		Px(13, 4, 4, 2, Primary);
		Px(2, 6, 5, 2, Mid);
		Px(11, 6, 5, 2, Mid);
		Px(3, 8, 4, 2, Primary);
		Px(11, 8, 4, 2, Primary);
		Px(7, 5, 4, 6, Primary);
		Px(8, 6, 2, 4, Light);
		Px(6, 11, 6, 2, Mid);
		Px(7, 13, 4, 2, Primary);
		Px(5, 14, 2, 2, Amber);
		Px(11, 14, 2, 2, Amber);
	}
}

/// <summary>Small gold eagle for the in-game info bar (18x18).</summary>
public partial class UiEagleMini : Control
{
	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		CustomMinimumSize = new Vector2(18, 18);
		Resized += QueueRedraw;
	}

	public override void _Draw()
	{
		Color gold = new("#F2BF38");
		Color light = new("#FFDF99");
		Color darkGold = new("#D4A41A");
		DrawRect(new Rect2(7, 2, 4, 12), gold);
		DrawRect(new Rect2(2, 5, 14, 4), gold);
		DrawRect(new Rect2(8, 6, 2, 4), light);
		DrawRect(new Rect2(6, 14, 6, 2), darkGold);
	}
}

/// <summary>
/// Pixel tank artwork for the role selection cards. Draws a 16x16 grid tank in
/// Sniper (cyan) or Tanker (amber) palette over a hangar backdrop.
/// </summary>
public partial class UiTankArt : Control
{
	private bool _isSniper = true;

	public void SetKind(bool isSniper)
	{
		_isSniper = isSniper;
		QueueRedraw();
	}

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Resized += QueueRedraw;
	}

	public override void _Draw()
	{
		Vector2 size = Size;
		if (size.X <= 0f || size.Y <= 0f) return;

		Color color = TankArt.Accent(_isSniper);

		// Hangar panel background + glow
		DrawRect(new Rect2(Vector2.Zero, size), new Color("#080A12"));
		Vector2 center = size * 0.5f;
		for (int i = 0; i < 8; i++)
		{
			float radius = 70f - i * 8f;
			DrawCircle(center, radius, new Color(color.R, color.G, color.B, 0.016f));
		}

		// 16px hangar grid
		for (float x = 16f; x < size.X; x += 16f)
			DrawLine(new Vector2(x, 0f), new Vector2(x, size.Y), new Color(color.R, color.G, color.B, 0.07f), 1f);
		for (float y = 16f; y < size.Y; y += 16f)
			DrawLine(new Vector2(0f, y), new Vector2(size.X, y), new Color(color.R, color.G, color.B, 0.07f), 1f);

		// 16x16 pixel tank centered
		float cell = Mathf.Floor(Mathf.Min(80f, Mathf.Min(size.X, size.Y - 12f)) / 16f);
		if (cell < 1f) cell = 1f;
		Vector2 origin = (size - new Vector2(cell * 16f, cell * 16f)) * 0.5f;

		TankArt.Paint(this, _isSniper, origin, cell);
	}
}

internal static class TankArt
{
	public static Color Accent(bool sniper) => sniper ? new Color("#4DB8FF") : new Color("#FF9933");

	public static void Paint(CanvasItem canvas, bool sniper, Vector2 origin, float cell)
	{
		Color color = Accent(sniper);
		Color light = sniper ? new Color("#CBE6FF") : new Color("#FFDCC2");
		Color dark = sniper ? new Color("#001E30") : new Color("#2E1500");

		void Px(float x, float y, float w, float h, Color c)
		{
			canvas.DrawRect(new Rect2(origin.X + x * cell, origin.Y + y * cell, w * cell, h * cell), c);
		}

		// Tracks
		Px(1, 3, 3, 11, dark);
		Px(12, 3, 3, 11, dark);
		Px(1, 4, 3, 1, color);
		Px(1, 7, 3, 1, color);
		Px(1, 10, 3, 1, color);
		Px(12, 4, 3, 1, color);
		Px(12, 7, 3, 1, color);
		Px(12, 10, 3, 1, color);

		if (sniper)
		{
			// Long single barrel
			Px(7, 0, 2, 7, light);
			Px(7, 1, 2, 1, color);
			// Hull + turret
			Px(4, 4, 8, 11, color);
			Px(5, 5, 6, 2, light);
			Px(4, 13, 8, 2, dark);
			Px(5, 6, 6, 6, color);
			Px(6, 7, 4, 4, light);
			Px(7, 8, 2, 2, dark);
		}
		else
		{
			// Twin short barrels
			Px(4, 1, 2, 6, light);
			Px(10, 1, 2, 6, light);
			Px(4, 2, 2, 1, color);
			Px(10, 2, 2, 1, color);
			// Heavy hull + wide turret
			Px(4, 4, 8, 11, color);
			Px(5, 5, 6, 2, light);
			Px(4, 13, 8, 2, dark);
			Px(4, 6, 8, 6, color);
			Px(5, 7, 6, 4, light);
			Px(7, 8, 2, 2, dark);
		}
	}
}
