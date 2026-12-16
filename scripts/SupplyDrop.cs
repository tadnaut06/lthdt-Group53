using System;
using BattleTank.Core.Models;
using Godot;

/// <summary>
/// Hòm thính rơi từ trên trời xuống. Khi chạm đất, người chơi bắn nổ để rơi ra phần thưởng.
/// </summary>
public partial class SupplyCrate : StaticBody2D
{
	private const float FallDuration = 1.1f;
	private const float StartHeight = 170f;

	private float _fallTimer = FallDuration;
	private bool _landed;
	internal SavedSupply Capture() => new() { Crate = true, X = GlobalPosition.X, Y = GlobalPosition.Y,
		Remaining = _fallTimer, RandomState = _rng.State };

	internal void Restore(SavedSupply state)
	{
		_rng.State = state.RandomState;
		_fallTimer = state.Remaining;
		_landed = _fallTimer <= 0;
		_collision.Disabled = !_landed;
	}
	private CollisionShape2D _collision;
	private readonly RandomNumberGenerator _rng = new();

	public override void _Ready()
	{
		AddToGroup("supply_crates");
		_rng.Randomize();

		_collision = new CollisionShape2D
		{
			Shape = new RectangleShape2D { Size = new Vector2(14f, 14f) },
			Disabled = true
		};
		AddChild(_collision);
		QueueRedraw();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_landed) return;

		_fallTimer -= (float)delta;
		if (_fallTimer <= 0f)
		{
			_fallTimer = 0f;
			_landed = true;
			if (_collision != null) _collision.Disabled = false;
		}
		QueueRedraw();
	}

	public void Hit(PlayerTank attacker = null)
	{
		// QueueFree only removes the crate at the end of the frame.
		if (!_landed || IsQueuedForDeletion()) return;

		var pickup = new SupplyPickup
		{
			Reward = (SupplyRewardType)_rng.RandiRange(0, 3),
			GlobalPosition = GlobalPosition
		};
		GetParent().CallDeferred(Node.MethodName.AddChild, pickup);
		QueueFree();
	}

	public override void _Draw()
	{
		float progress = 1f - (_fallTimer / FallDuration);
		float height = _landed ? 0f : Mathf.Lerp(StartHeight, 0f, progress);

		// Bóng trên mặt đất
		float shadowRadius = Mathf.Lerp(3f, 8f, progress);
		DrawCircle(new Vector2(0, 5), shadowRadius, new Color(0, 0, 0, 0.35f));

		Vector2 center = new(0, -height);
		if (!_landed)
		{
			// Dù thả thính
			DrawArc(center + new Vector2(0, -14), 9f, Mathf.Pi, Mathf.Tau, 12, Colors.White, 2f);
			DrawLine(center + new Vector2(-8, -14), center + new Vector2(-4, -6), Colors.LightGray, 1f);
			DrawLine(center + new Vector2(8, -14), center + new Vector2(4, -6), Colors.LightGray, 1f);
		}

		// Thân hòm thính
		Rect2 box = new(center - new Vector2(7, 7), new Vector2(14, 14));
		DrawRect(box, new Color(0.55f, 0.35f, 0.16f));
		DrawRect(box, new Color(0.95f, 0.78f, 0.25f), false, 1.5f);
		DrawLine(center + new Vector2(-6, -6), center + new Vector2(6, 6), new Color(0.85f, 0.65f, 0.2f), 1.5f);
		DrawLine(center + new Vector2(-6, 6), center + new Vector2(6, -6), new Color(0.85f, 0.65f, 0.2f), 1.5f);
	}
}

/// <summary>
/// Phần thưởng rơi ra sau khi bắn nổ hòm thính; xe tăng chạy tới để ăn.
/// </summary>
public partial class SupplyPickup : Area2D
{
	public SupplyRewardType Reward { get; init; } = SupplyRewardType.Heal;
	private float _lifeTimer = 18f;
	internal SavedSupply Capture() => new() { Reward = (int)Reward, X = GlobalPosition.X,
		Y = GlobalPosition.Y, Remaining = _lifeTimer };
	internal void Restore(float remaining) => _lifeTimer = remaining;

	public override void _Ready()
	{
		AddToGroup("supply_pickups");
		var shape = new CollisionShape2D
		{
			Shape = new RectangleShape2D { Size = new Vector2(14f, 14f) }
		};
		AddChild(shape);
		BodyEntered += OnBodyEntered;
		QueueRedraw();
	}

	public override void _PhysicsProcess(double delta)
	{
		_lifeTimer -= (float)delta;
		if (_lifeTimer <= 0f)
		{
			QueueFree();
			return;
		}
		QueueRedraw();
	}

	private void OnBodyEntered(Node2D body)
	{
		if (IsQueuedForDeletion() || body is not PlayerTank player || player.IsDead) return;
		if (player.IsDowned && Reward != SupplyRewardType.Heal) return;
		// Claim it before any reward signals can trigger another pickup.
		QueueFree();
		ApplyReward(player);
	}

	private void ApplyReward(PlayerTank player)
	{
		(GetTree().GetFirstNodeInGroup("audio_manager") as AudioManager)?.PlayPickup();
		(GetTree().GetFirstNodeInGroup("wave_manager") as WaveManager)?.NotifyPickup(player.PlayerId, Reward);
		switch (Reward)
		{
			case SupplyRewardType.Rage:
				player.AddRage(50);
				GD.Print($"P{player.PlayerId} nhặt thính: +50 NỘ!");
				break;
			case SupplyRewardType.Heal:
				player.Heal(2);
				GD.Print($"P{player.PlayerId} nhặt thính: +2 HP!");
				break;
			case SupplyRewardType.RepairBase:
				if (GetTree().GetFirstNodeInGroup("wave_manager") is WaveManager wm)
				{
					wm.RepairBaseAndWalls(2, 8);
				}
				GD.Print($"P{player.PlayerId} nhặt thính: HỒI PHỤC CĂN CỨ & TƯỜNG GẠCH!");
				break;
			case SupplyRewardType.Overdrive:
				player.ActivateOverdrive(6f);
				GD.Print($"P{player.PlayerId} nhặt thính: TĂNG TỐC & BẮN NHANH 6s!");
				break;
		}
	}

	public override void _Draw()
	{
		if (_lifeTimer < 3f && Mathf.Sin(_lifeTimer * 18f) < 0f) return;

		float pulse = 0.5f + 0.5f * Mathf.Sin((float)Time.GetTicksMsec() * 0.01f);
		Color color = Reward switch
		{
			SupplyRewardType.Rage => new Color(0.2f, 0.65f, 1f),
			SupplyRewardType.Heal => new Color(0.25f, 0.95f, 0.4f),
			SupplyRewardType.RepairBase => new Color(1f, 0.8f, 0.2f),
			_ => new Color(0.95f, 0.35f, 0.95f)
		};

		DrawCircle(Vector2.Zero, 7f + pulse * 1.5f, new Color(color.R, color.G, color.B, 0.28f));
		DrawRect(new Rect2(-5, -5, 10, 10), color);
		DrawRect(new Rect2(-5, -5, 10, 10), Colors.White, false, 1f);

		// Ký hiệu phân biệt loại phần thưởng
		switch (Reward)
		{
			case SupplyRewardType.Heal:
				DrawLine(new Vector2(-3, 0), new Vector2(3, 0), Colors.White, 1.8f);
				DrawLine(new Vector2(0, -3), new Vector2(0, 3), Colors.White, 1.8f);
				break;
			case SupplyRewardType.Rage:
				DrawLine(new Vector2(-2, 3), new Vector2(1, -1), Colors.White, 1.5f);
				DrawLine(new Vector2(1, -1), new Vector2(-1, -1), Colors.White, 1.5f);
				DrawLine(new Vector2(-1, -1), new Vector2(2, -4), Colors.White, 1.5f);
				break;
			case SupplyRewardType.RepairBase:
				DrawRect(new Rect2(-3, -2, 6, 4), Colors.White, false, 1.2f);
				break;
			case SupplyRewardType.Overdrive:
				DrawCircle(Vector2.Zero, 2.2f, Colors.White);
				break;
		}
	}
}
