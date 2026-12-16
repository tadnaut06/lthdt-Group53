using Godot;
using BattleTank.Core.Entities;
using BattleTank.Core.Models;
using BattleTank.Core.Patterns;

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

	private static readonly ObjectPool<BulletCore> Flights = new(
		() => new BulletCore(), flight => flight.Active = false, initialSize: 16);
	private BulletCore _flight;
	private Sprite2D _sprite;

	public override void _Ready()
	{
		AddToGroup("live_flights");
		_flight = Flights.Acquire();
		_flight.Reset(new Vec2(Position.X, Position.Y), new Vec2(Direction.X, Direction.Y),
			Speed, Damage, MaxRange, FromPlayer);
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

	internal SavedFlight Capture() => new()
	{
		X = GlobalPosition.X, Y = GlobalPosition.Y, Dx = Direction.X, Dy = Direction.Y,
		Speed = Speed, Range = MaxRange, Distance = _flight.Traveled, Damage = Damage,
		Owner = IsInstanceValid(OwnerPlayer) ? OwnerPlayer.PlayerId : 0,
		ScaleX = VisualScale.X, ScaleY = VisualScale.Y, Tint = Tint.ToRgba32(),
		Friendly = FromPlayer, Piercing = DestroyEnemyBullets, Regular = IsInGroup(EnemyTank.ShotGroup)
	};

	internal static void Restore(SavedFlight f, Node parent, PackedScene scene)
	{
		var b = scene.Instantiate<Bullet>();
		b.Position = new Vector2(f.X, f.Y);
		b.Direction = new Vector2(f.Dx, f.Dy);
		b.Speed = f.Speed;
		b.Damage = f.Damage;
		b.MaxRange = f.Range;
		b.Tint = new Color(f.Tint);
		b.VisualScale = new Vector2(f.ScaleX, f.ScaleY);
		b.FromPlayer = f.Friendly;
		b.DestroyEnemyBullets = f.Piercing;
		foreach (var p in parent.GetTree().GetNodesInGroup("players"))
			if (p is PlayerTank tank && tank.PlayerId == f.Owner) b.OwnerPlayer = tank;
		if (f.Regular) b.AddToGroup(EnemyTank.ShotGroup);
		parent.AddChild(b);
		b._flight.RestoreDistance(f.Distance);
	}

	public override void _ExitTree()
	{
		Flights.Release(_flight);
		_flight = null;
	}

	public override void _PhysicsProcess(double delta)
	{
		_flight.Step((float)delta);
		Position = new Vector2(_flight.Position.X, _flight.Position.Y);
		if (MaxRange > 0f)
		{
			if (_sprite != null)
			{
				// Mờ dần nhẹ ở 25% tầm bắn cuối để thấy rõ tầm ngắn của Tanker
				float remainRatio = Mathf.Clamp((MaxRange - _flight.Traveled) / (MaxRange * 0.25f), 0.25f, 1f);
				_sprite.Modulate = new Color(Tint.R, Tint.G, Tint.B, remainRatio);
			}
			if (!_flight.Active)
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
		if (IsQueuedForDeletion()) return;
		if (body is PlayerTank player)
		{
			if (FromPlayer) return; // Không bắn nhầm đồng đội
			player.TakeDamage(1);
			QueueFree();
			return;
		}

		if (body is IEnemyTarget target)
		{
			if (!FromPlayer) return;
			target.TakeDamage(Damage, Direction, OwnerPlayer);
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
