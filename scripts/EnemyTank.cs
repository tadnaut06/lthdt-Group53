using System;
using System.Collections.Generic;
using BattleTank.Core.AI;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;
using Godot;

public partial class EnemyTank : CharacterBody2D, IEnemyTarget
{
	public float HitRadius => 6f;
	[Signal] public delegate void EnemyDiedEventHandler();

	[Export] public float Speed = 35f;
	[Export] public int Hp { get; private set; } = 4;
	[Export] public PackedScene BulletScene;

	public EnemyAIType AiType { get; private set; } = EnemyAIType.PlayerChaser;
	public IAIStrategy Strategy { get; private set; }
	public int MaxHp { get; private set; }

	public void RestoreHealth(int hp, int maxHp)
	{
		Hp = Math.Max(1, hp);
		MaxHp = Math.Max(Hp, maxHp);
	}

	private static readonly Vector2[] Dirs =
	{
		Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right
	};

	private readonly RandomNumberGenerator _rng = new();
	private Vector2 _dir = Vector2.Down;
	private double _changeTimer;
	private double _shootTimer;
	internal const string ShotGroup = "regular_enemy_shots";
	private WaveManager _manager;
	private double _stuckTimer;
	private readonly bool[] _clearDirs = new bool[4];
	private Vector2 _lastPos;
	private Sprite2D _sprite;
	private TileMapLayer _tileMap;
	private float _targetAlpha = 1f;

	public override void _Ready()
	{
		AddToGroup("enemies");
		_manager = GetTree().GetFirstNodeInGroup("wave_manager") as WaveManager;
		CollisionMask |= 2; // Chặn đi qua sông (layer 2), nhưng đạn (mask 1) vẫn bay qua được
		MaxHp = Math.Max(MaxHp, Hp);
		_rng.Randomize();
		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		_tileMap = GetTree().GetFirstNodeInGroup("tile_map") is TileMapLayer layer
			? layer
			: GetParent().GetNodeOrNull<TileMapLayer>("TileMapLayer");
		_lastPos = GlobalPosition;
		if (Strategy == null)
		{
			SetAiType(EnemyAIFactory.SelectType(_rng.Randi()));
		}
		PickDirection(avoidCurrent: false);
		_shootTimer = _rng.RandfRange(0.9f, 2.0f);
		QueueRedraw();
	}

	internal SavedEnemyDTO Capture() => new()
	{
		X = GlobalPosition.X, Y = GlobalPosition.Y, Hp = Hp, MaxHp = MaxHp, AiType = AiType,
		Speed = Speed, DirX = _dir.X, DirY = _dir.Y, LastX = _lastPos.X, LastY = _lastPos.Y,
		Change = _changeTimer, Shoot = _shootTimer, Stuck = _stuckTimer, RandomState = _rng.State
	};

	internal void RestoreBehaviour(SavedEnemyDTO saved)
	{
		_dir = new Vector2(saved.DirX, saved.DirY);
		_lastPos = new Vector2(saved.LastX, saved.LastY);
		_changeTimer = saved.Change;
		_shootTimer = saved.Shoot;
		_stuckTimer = saved.Stuck;
		_rng.State = saved.RandomState;
		if (_sprite != null) _sprite.Rotation = _dir.Angle() + Mathf.Pi / 2;
	}

	public void SetAiType(EnemyAIType aiType)
	{
		AiType = aiType;
		Strategy = EnemyAIFactory.Create(aiType);
	}

	public override void _PhysicsProcess(double delta)
	{
		Velocity = _dir * Speed;
		MoveAndSlide();

		_floatAlphaFromBush(delta);

		// Phát hiện kẹt góc hoặc va chạm tường
		_stuckTimer += delta;
		bool collided = GetSlideCollisionCount() > 0;
		bool stuck = false;
		if (_stuckTimer >= 0.35)
		{
			stuck = GlobalPosition.DistanceTo(_lastPos) < 2.0f;
			_lastPos = GlobalPosition;
			_stuckTimer = 0;
		}

		_changeTimer -= delta;
		if (collided || stuck)
		{
			PickDirection(avoidCurrent: true, recovering: stuck);
		}
		else if (_changeTimer <= 0)
		{
			PickDirection(avoidCurrent: false);
		}

		_shootTimer -= delta;
		if (_shootTimer <= 0)
		{
			// Stagger retries so a group becoming ready together cannot fire as a burst.
			if (BulletScene == null || (_manager != null && !_manager.TryReserveEnemyShot()))
			{
				_shootTimer = _rng.RandfRange(0.12f, 0.32f);
				return;
			}
			Shoot();
			_shootTimer = HasTargetInLineOfSight()
				? _rng.RandfRange(1.1f, 1.5f)
				: _rng.RandfRange(1.4f, 2.6f);
		}
	}

	private bool ProbeDirections(float distance, bool avoidCurrent)
	{
		bool any = false;
		for (int i = 0; i < Dirs.Length; i++)
		{
			_clearDirs[i] = !(avoidCurrent && Dirs[i] == _dir)
				&& !TestMove(GlobalTransform, Dirs[i] * distance);
			any |= _clearDirs[i];
		}
		return any;
	}

	private void PickDirection(bool avoidCurrent, bool recovering = false)
	{
		// Prefer a full tile of clearance at corners. A shorter move can still
		// line up the hull with the only exit in a narrow passage.
		if (!ProbeDirections(avoidCurrent ? MapDesigner.TileSize : 6f, avoidCurrent)
			&& !ProbeDirections(6f, avoidCurrent)
			&& !ProbeDirections(1f, false))
		{
			_changeTimer = 0.1;
			return;
		}

		Vec2? playerPos = FindNearestAlivePlayerPos();
		Vec2 basePos = GetTree().GetFirstNodeInGroup("base") is Node2D eagle
			? new Vec2(eagle.GlobalPosition.X, eagle.GlobalPosition.Y)
			: new Vec2(248f, 456f);

		Vec2 selfPos = new(GlobalPosition.X, GlobalPosition.Y);
		Vec2 current = new(_dir.X, _dir.Y);
		Vec2 chosen = Strategy.ChooseDirection(selfPos, current, playerPos, basePos, _clearDirs, _rng.RandfRange(-1.1f, 1.1f));
		if (recovering)
{
    int available = 0;

    for (int i = 0; i < _clearDirs.Length; i++)
    {
        // Bỏ qua hướng có vật cản
        if (!_clearDirs[i])
            continue;

        // Tính tích vô hướng
        float dot = Dirs[i].Dot(_dir);

        // Chỉ xét hướng vuông góc
        if (Mathf.Abs(dot) > 0.01f)
            continue;

        // Chọn ngẫu nhiên giữa các hướng ngang hợp lệ
        available++;

        if (_rng.RandiRange(1, available) == 1)
        {
            chosen = new Vec2(Dirs[i].X, Dirs[i].Y);
        }
    }
}


		_dir = new Vector2(chosen.X, chosen.Y);
		if (_sprite != null)
			_sprite.Rotation = _dir.Angle() + Mathf.Pi / 2;
		_changeTimer = _rng.RandfRange(1.2f, 2.8f);
	}

	private Vec2? FindNearestAlivePlayerPos()
	{
		PlayerTank nearestPlayer = null;
		float bestDist = float.MaxValue;

		foreach (Node node in GetTree().GetNodesInGroup("players"))
		{
			if (node is not PlayerTank player || player.IsDead || player.IsDowned) continue;
			float d = GlobalPosition.DistanceTo(player.GlobalPosition);
			if (d < bestDist)
			{
				bestDist = d;
				nearestPlayer = player;
			}
		}

		return nearestPlayer != null
			? new Vec2(nearestPlayer.GlobalPosition.X, nearestPlayer.GlobalPosition.Y)
			: null;
	}

	private bool HasTargetInLineOfSight()
	{
		const float alignTolerance = 14f;

		foreach (Node node in GetTree().GetNodesInGroup("players"))
		{
			if (node is not PlayerTank player || player.IsDead || player.IsDowned) continue;
			if (IsAlignedAhead(player.GlobalPosition, alignTolerance)) return true;
		}

		if (GetTree().GetFirstNodeInGroup("base") is Node2D eagle &&
			IsAlignedAhead(eagle.GlobalPosition, alignTolerance))
		{
			return true;
		}

		return false;
	}

	private bool IsAlignedAhead(Vector2 targetPos, float tolerance)
	{
		Vector2 diff = targetPos - GlobalPosition;
		float forward = diff.Dot(_dir);
		if (forward <= 8f || forward > 260f) return false;

		float lateral = Mathf.Abs(diff.X * _dir.Y - diff.Y * _dir.X);
		return lateral <= tolerance;
	}

	private void Shoot()
	{
		if (BulletScene == null) return;

		var bullet = BulletScene.Instantiate<Bullet>();
		bullet.Direction = _dir;
		bullet.FromPlayer = false;
		bullet.AddToGroup(ShotGroup);
		bullet.GlobalPosition = GlobalPosition + _dir * 8f;
		GetParent().AddChild(bullet);
	}

	private float MinDistanceToTree()
	{
		if (_tileMap == null) return float.MaxValue;

		var cells = _tileMap.GetUsedCells();
		if (cells.Count == 0) return float.MaxValue;

		float best = float.MaxValue;
		foreach (var cell in cells)
		{
			var source = _tileMap.GetCellTileData(cell);
			if (source == null) continue;
			var type = source.GetCustomData("type").AsString();
			if (type != "tree") continue;

			var worldPos = _tileMap.MapToLocal(cell) + new Vector2(8, 8);
			float d = GlobalPosition.DistanceTo(worldPos);
			if (d < best) best = d;
		}
		return best;
	}

	private void _floatAlphaFromBush(double delta)
	{
		if (_sprite == null) return;

		float minDist;
		try { minDist = MinDistanceToTree(); }
		catch { minDist = float.MaxValue; }

		float target = (minDist < 24f) ? 0.35f : 1f;
		if (Math.Abs(target - _targetAlpha) > 0.05f)
			_targetAlpha = target;

		float current = _sprite.Modulate.A;
		if (Math.Abs(current - _targetAlpha) > 1e-5f)
			_sprite.Modulate = new Color(_sprite.Modulate.R, _sprite.Modulate.G,
				_sprite.Modulate.B, Mathf.MoveToward(current, _targetAlpha, (float)delta * 6f));
	}

	public void TakeDamage(int damage, Vector2 direction, PlayerTank attacker = null)
	{
		if (Hp <= 0 || damage <= 0) return;

		Hp = Math.Max(0, Hp - damage);
		(GetTree().GetFirstNodeInGroup("audio_manager") as AudioManager)?.PlayHit();
		QueueRedraw();
		if (Hp <= 0)
		{
			attacker?.AddRage(25);
			Die();
		}
		else if (_sprite != null)
		{
			_sprite.Modulate = Colors.White;
			var tween = CreateTween();
			tween.TweenProperty(_sprite, "modulate", new Color(0.99f, 0.03f, 0.01f), 0.15);
		}
	}

	public override void _Draw()
	{
		if (Hp <= 0 || MaxHp <= 0) return;

		if (AiType == EnemyAIType.Sentinel)
			DrawArc(Vector2.Zero, 9f, 0, Mathf.Tau, 16, Colors.Cyan, 1f);
		float barWidth = 14f;
		float barHeight = 2f;
		Vector2 barPos = new(-barWidth / 2f, -11f);

		DrawRect(new Rect2(barPos - new Vector2(0.5f, 0.5f), new Vector2(barWidth + 1f, barHeight + 1f)), Colors.Black);
		float ratio = (float)Hp / MaxHp;
		DrawRect(new Rect2(barPos, new Vector2(barWidth * ratio, barHeight)), Colors.OrangeRed);
	}

	public void Die()
	{
		EmitSignal(SignalName.EnemyDied);
		QueueFree();
	}
}
