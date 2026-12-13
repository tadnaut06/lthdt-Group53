using Godot;

public partial class Bullet : Area2D
{
	[Export] public float Speed = 350f;
	[Export] public int Damage = 1;
	public Vector2 Direction = Vector2.Up;
	public bool FromPlayer = true; // true: đạn của người chơi, false: đạn của địch
	public Color Tint = Colors.White;
	public float MaxRange = 0f; // <= 0: bắn xa vô hạn
	public bool DestroyEnemyBullets = false;
	public Vector2 VisualScale = Vector2.One;
	public PlayerTank OwnerPlayer;

	private float _traveled = 0f;
	private Sprite2D _sprite;

	public override void _Ready()
	{
		Rotation = Direction.Angle() + Mathf.Pi / 2;
		BodyEntered += OnBodyEntered;
		AreaEntered += OnAreaEntered;

		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		if (_sprite != null)
		{
			_sprite.Modulate = Tint;
			_sprite.Scale = VisualScale;
		}

		var notifier = GetNodeOrNull<VisibleOnScreenNotifier2D>("notifier");
		if (notifier == null)
			notifier = GetNodeOrNull<VisibleOnScreenNotifier2D>("Notifier");

		if (notifier != null)
			notifier.ScreenExited += QueueFree;
	}

	public override void _PhysicsProcess(double delta)
	{
		float step = Speed * (float)delta;
		Position += Direction * step;
		if (MaxRange > 0f)
		{
			_traveled += step;
			if (_sprite != null)
			{
				// Mờ dần nhẹ ở 25% tầm bắn cuối để thấy rõ tầm ngắn của Tanker
				float remainRatio = Mathf.Clamp((MaxRange - _traveled) / (MaxRange * 0.25f), 0.25f, 1f);
				_sprite.Modulate = new Color(Tint.R, Tint.G, Tint.B, remainRatio);
			}
			if (_traveled >= MaxRange)
			{
				QueueFree();
				return;
			}
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		// Đạn Sniper có vệt tia sáng xanh trắng kéo dài phía sau
		if (FromPlayer && DestroyEnemyBullets)
		{
			DrawLine(new Vector2(0, 2), new Vector2(0, 14), new Color(0.25f, 0.85f, 1f, 0.5f), 3.5f);
			DrawLine(new Vector2(0, 0), new Vector2(0, 9), Colors.White, 1.5f);
		}
	}

	private void OnAreaEntered(Area2D area)
	{
		if (DestroyEnemyBullets && FromPlayer && area is Bullet other && !other.FromPlayer)
		{
			other.QueueFree();
		}
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body is PlayerTank player)
		{
			if (FromPlayer) return; // Không bắn nhầm đồng đội
			player.TakeDamage(1);
			QueueFree();
			return;
		}

		if (body is EnemyTank enemy)
		{
			if (!FromPlayer) return; // Địch không bắn nhầm địch
			enemy.TakeDamage(Damage, OwnerPlayer);
			QueueFree();
			return;
		}

		if (body is BossTank boss)
		{
			if (!FromPlayer) return; // Đạn của boss không bắn nhầm boss
			boss.TakeDamage(Damage, Direction, OwnerPlayer);
			QueueFree();
			return;
		}

		if (body is SupplyCrate crate)
		{
			if (!FromPlayer) return;
			crate.Hit(OwnerPlayer);
			QueueFree();
			return;
		}

		if (body is EagleBase eagle)
		{
			if (!FromPlayer)
			{
				eagle.TakeDamage(1);
			}
			QueueFree();
			return;
		}

		if (body is TileMapLayer layer)
		{
			// Kiểm tra nhiều điểm quanh đầu đạn để không bị trượt ô gạch khi bắn sát tường
			Vector2[] probes =
			{
				GlobalPosition,
				GlobalPosition + Direction * 4f,
				GlobalPosition - Direction * 3f,
			};

			foreach (Vector2 hitPos in probes)
			{
				Vector2I cell = layer.LocalToMap(layer.ToLocal(hitPos));
				var data = layer.GetCellTileData(cell);
				if (data == null) continue;

				if (data.GetCustomData("type").AsString() == "brick")
				{
					layer.EraseCell(cell);
				}
				break;
			}
		}

		QueueFree();
	}
}
