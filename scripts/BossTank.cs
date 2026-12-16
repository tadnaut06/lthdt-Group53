using System;
using BattleTank.Core.Models;
using Godot;

/// <summary>
/// Lớp cơ sở cho mọi boss.
/// Boss được thêm vào group "enemies" nên wave chỉ được tính là dọn xong
/// khi cả lính thường lẫn boss đều đã chết.
/// </summary>
public abstract partial class BossTank : CharacterBody2D, IEnemyTarget
{
	public float HitRadius => 14f;
	[Signal] public delegate void BossHpChangedEventHandler(string bossName, int currentHp, int maxHp);
	[Signal] public delegate void BossDefeatedEventHandler(string bossName);

	[Export] public string BossName = "BOSS";
	[Export] public int MaxHp = 20;
	[Export] public PackedScene BulletScene;

	public int CurrentHp { get; private set; }
	public bool IsDefeated => CurrentHp <= 0;

	protected Sprite2D Sprite;
	protected readonly RandomNumberGenerator Rng = new();
	protected Vector2 Facing = Vector2.Down;

	private Color _baseColor = Colors.White;

	public override void _Ready()
	{
		if (CurrentHp <= 0) CurrentHp = MaxHp;
		AddToGroup("enemies");
		CollisionMask |= 2; // Chặn đi qua sông (layer 2)
		Rng.Randomize();

		Sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		if (Sprite != null)
		{
			_baseColor = Sprite.Modulate;
		}

		BossReady();
		EmitSignal(SignalName.BossHpChanged, BossName, CurrentHp, MaxHp);
		QueueRedraw();
	}

	public override void _PhysicsProcess(double delta) => Think(delta);

	/// <summary>Khởi tạo riêng của từng boss.</summary>
	protected abstract void BossReady();
	internal abstract void ConfigureSpeed(float speed);
	internal abstract void CaptureBehaviour(SavedBossDTO data);
	internal abstract void RestoreBehaviour(SavedBossDTO data);

	public void RestoreHealth(int hp, int maxHp)
	{
		MaxHp = maxHp;
		CurrentHp = hp;
	}

	protected abstract void Think(double delta);

	/// <param name="hitDirection">Hướng bay của viên đạn (dùng cho boss có giáp).</param>
	public virtual void TakeDamage(int damage, Vector2 hitDirection, PlayerTank attacker = null)
	{
		if (IsDefeated) return;
		ApplyDamage(damage, attacker);
	}

	protected void ApplyDamage(int damage, PlayerTank attacker = null)
	{
		if (damage <= 0 || IsDefeated) return;
		CurrentHp = Math.Max(0, CurrentHp - damage);
		EmitSignal(SignalName.BossHpChanged, BossName, CurrentHp, MaxHp);
		QueueRedraw();
		Flash();

		if (CurrentHp <= 0)
		{
			attacker?.AddRage(100);
			Die();
		}
	}

	/// <param name="tint">Màu loé; mặc định trắng, boss có giáp dùng màu khác khi đỡ đạn.</param>
	protected void Flash(Color? tint = null)
	{
		if (Sprite == null) return;
		Sprite.Modulate = tint ?? Colors.White;
		var tween = CreateTween();
		tween.TweenProperty(Sprite, "modulate", _baseColor, 0.15f);
	}

	protected void SpawnBullet(Vector2 direction, float speed = 240f, Color? tint = null)
	{
		if (BulletScene == null) return;

		Vector2 dir = direction.Normalized();
		if (dir == Vector2.Zero) dir = Vector2.Down;

		var bullet = BulletScene.Instantiate<Bullet>();
		bullet.Direction = dir;
		bullet.FromPlayer = false;
		bullet.Speed = speed;
		if (tint.HasValue) bullet.Tint = tint.Value;
		bullet.GlobalPosition = GlobalPosition + dir * 18f;
		GetParent().AddChild(bullet);
	}

	/// <summary>Gọi viện binh quanh boss (dùng chung cho mọi boss).</summary>
	protected void SpawnMinion(PackedScene scene, float distance, float speed)
	{
		if (scene == null) return;

		var minion = scene.Instantiate<EnemyTank>();
		float angle = Rng.RandfRange(0f, Mathf.Tau);
		minion.GlobalPosition = GlobalPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
		minion.Speed = speed;
		GetParent().CallDeferred(Node.MethodName.AddChild, minion);
	}

	protected PlayerTank FindNearestPlayer()
	{
		PlayerTank best = null;
		float bestDist = float.MaxValue;

		foreach (Node node in GetTree().GetNodesInGroup("players"))
		{
			if (node is PlayerTank p && !p.IsDead)
			{
				float dist = GlobalPosition.DistanceTo(p.GlobalPosition);
				if (dist < bestDist)
				{
					bestDist = dist;
					best = p;
				}
			}
		}

		return best;
	}

	protected void FaceTowards(Vector2 direction)
	{
		if (direction == Vector2.Zero) return;

		Facing = direction.Normalized();
		if (Sprite != null)
		{
			Sprite.Rotation = Facing.Angle() + Mathf.Pi / 2f;
		}
	}

	/// <summary>Hướng 4 chiều từ boss tới một điểm.</summary>
	protected static Vector2 DirTo(Vector2 from, Vector2 to)
	{
		Vector2 diff = to - from;
		return Mathf.Abs(diff.X) > Mathf.Abs(diff.Y)
			? (diff.X > 0 ? Vector2.Right : Vector2.Left)
			: (diff.Y > 0 ? Vector2.Down : Vector2.Up);
	}

	/// <summary>Quay giáp về phía người chơi gần nhất, thỉnh thoảng đổi mục tiêu sang căn cứ.</summary>
	protected void FaceTowardsPlayerOrBase()
	{
		PlayerTank player = FindNearestPlayer();
		if (player != null && Rng.Randf() < 0.65f)
		{
			FaceTowards(DirTo(GlobalPosition, player.GlobalPosition));
			return;
		}

		Node baseNode = GetTree().GetFirstNodeInGroup("base");
		if (baseNode is Node2D eagle)
		{
			FaceTowards(DirTo(GlobalPosition, eagle.GlobalPosition));
		}
	}

	public override void _Draw()
	{
		if (IsDefeated || MaxHp <= 0) return;

		float barWidth = Sprite != null ? 16f * Sprite.Scale.X : 26f;
		float barHeight = 3.5f;
		float yOffset = -(Sprite != null ? 8f * Sprite.Scale.Y + 6f : 19f);
		Vector2 barPos = new(-barWidth / 2f, yOffset);

		DrawRect(new Rect2(barPos - Vector2.One, new Vector2(barWidth + 2f, barHeight + 2f)), Colors.Black);

		float hpRatio = (float)CurrentHp / MaxHp;
		Color hpColor = hpRatio > 0.5f ? Colors.Green : (hpRatio > 0.25f ? Colors.Orange : Colors.Red);
		DrawRect(new Rect2(barPos, new Vector2(barWidth * hpRatio, barHeight)), hpColor);
	}

	public void Die()
	{
		GD.Print($"{BossName} ĐÃ BỊ HẠ!");
		EmitSignal(SignalName.BossDefeated, BossName);
		QueueFree();
	}
}
