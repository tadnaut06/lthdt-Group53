using System;
using Godot;
using BattleTank.Core.Models;
using BattleTank.Core.Entities;

public partial class PlayerTank : CharacterBody2D
{
	[Signal] public delegate void PlayerDownedEventHandler(int playerId);
	[Signal] public delegate void PlayerRevivedEventHandler(int playerId);
	[Signal] public delegate void PlayerDiedEventHandler(int playerId);
	[Signal] public delegate void PlayerHpChangedEventHandler(int playerId, int currentHp, int maxHp);

	public const int MaxRage = 100;

	[Export] public int PlayerId = 1;
	[Export] public TankRole Role = TankRole.Sniper;
	[Export] public float Speed = 90f;
	[Export] public PackedScene BulletScene;
	[Export] public double ShootCooldown = 0.35;
	[Export] public int MaxHp = 3;
	[Export] public float DownedTimeLimit = 15f;
	[Export] public float ReviveDistance = 32f;
	[Export] public float ReviveTimeRequired = 3.0f;

	public int CurrentHp { get; private set; }
	public int CurrentRage { get; private set; }
	public bool IsDowned { get; private set; }
	public bool IsDead { get; private set; }
	public bool IsSkillActive { get; private set; }
	public bool IsSkillReady => CurrentRage >= MaxRage && !IsSkillActive && !IsDowned && !IsDead;
	public bool IsInvincible => IsSkillActive && Role == TankRole.Tanker;
	public float CurrentDownedTimer { get; private set; }
	public float ReviveProgress { get; private set; }

	private Vector2 _facing = Vector2.Up;
	private Vector2 _currentDir = Vector2.Zero;
	private KeyboardInput _keyboard;
	private BattleTank.Core.Rules.PlayerControls _controls;
	private double _cooldown = 0;
	private float _skillTimer = 0f;
	public float SkillRemaining => _skillTimer;
	private double _beamTickTimer = 0;
	private float _overdriveTimer = 0f;
	public float OverdriveRemaining => _overdriveTimer;
	private Node2D _sprite;
	private Color _playerColor;
	private TileMapLayer _tileMap;
	private float _targetAlpha = 1f;

	private string _actionLeft;
	private string _actionRight;
	private string _actionUp;
	private string _actionDown;
	private string _actionShoot;
	private string _actionSkill;

	public override void _Ready()
	{
		AddToGroup("players");
		CollisionMask |= 2; // Chặn đi qua sông (layer 2), đạn vẫn bay qua được
		ApplyRoleStats();
		CurrentHp = MaxHp;
		_sprite = GetNode<Node2D>("Sprite2D");

		SetupInputs();

		_playerColor = PlayerId == 1 ? new Color(1.0f, 0.85f, 0.3f) : new Color(0.3f, 0.8f, 1.0f);
		_sprite.Draw += () => TankArt.Paint(_sprite, Role == TankRole.Sniper, new Vector2(-8, -8), 1f);
		_sprite.Rotation = _facing.Angle() + Mathf.Pi / 2;

		_tileMap = GetParent().GetNodeOrNull<TileMapLayer>("TileMapLayer");
		EmitSignal(SignalName.PlayerHpChanged, PlayerId, CurrentHp, MaxHp);
	}

	private GameBalanceConfig _balance = new();
	private RoleStatsConfig Stats => _balance.GetRoleStats(Role);

	public void SetRole(TankRole role) => ConfigureRole(role, _balance);

	public void ConfigureRole(TankRole role, GameBalanceConfig balance)
	{
		if (balance != null) _balance = balance;
		Role = role;
		_sprite?.QueueRedraw();
		ApplyRoleStats();
		CurrentHp = MaxHp;
		EmitSignal(SignalName.PlayerHpChanged, PlayerId, CurrentHp, MaxHp);
	}

	public void RestoreFromSave(int hp, int rage, bool isDead, Vector2 pos)
	{
		GlobalPosition = pos;
		CurrentHp = Math.Clamp(hp, 0, MaxHp);
		CurrentRage = Math.Clamp(rage, 0, MaxRage);
		IsDowned = false;
		IsDead = isDead;
		Visible = !isDead;
		SetPhysicsProcess(!isDead);
		EmitSignal(SignalName.PlayerHpChanged, PlayerId, CurrentHp, MaxHp);
		QueueRedraw();
	}

	public SavedPlayerDTO CapturePlayer() => new()
	{
		PlayerId = PlayerId, Role = Role, Hp = CurrentHp, Rage = CurrentRage,
		X = GlobalPosition.X, Y = GlobalPosition.Y, IsDead = IsDead,
		Cooldown = Math.Max(0, _cooldown), BeamTick = Math.Max(0, _beamTickTimer),
		SkillRemaining = IsSkillActive ? _skillTimer : 0, OverdriveRemaining = _overdriveTimer,
		DownedRemaining = IsDowned ? CurrentDownedTimer : 0, ReviveProgress = ReviveProgress,
		FacingX = _facing.X, FacingY = _facing.Y
	};

	public void RestorePlayer(SavedPlayerDTO saved)
	{
		RestoreFromSave(saved.Hp, saved.Rage, saved.IsDead, new Vector2(saved.X, saved.Y));
		_cooldown = saved.Cooldown;
		_beamTickTimer = saved.BeamTick;
		_skillTimer = saved.SkillRemaining;
		IsSkillActive = !IsDead && _skillTimer > 0;
		_overdriveTimer = saved.OverdriveRemaining;
		_facing = new Vector2(saved.FacingX, saved.FacingY).Normalized();
		if (_facing == Vector2.Zero) _facing = Vector2.Up;
		_sprite.Rotation = _facing.Angle() + Mathf.Pi / 2;
		if (CurrentHp == 0 && !IsDead && !GameConfig.IsSinglePlayer)
		{
			EnterDownedState();
			if (saved.DownedRemaining > 0) CurrentDownedTimer = saved.DownedRemaining;
			ReviveProgress = saved.ReviveProgress;
		}
	}

	private void ApplyRoleStats()
	{
		MaxHp = Stats.MaxHp;
		Speed = Stats.Speed;
		ShootCooldown = Stats.ShootCooldown;
	}

	private void SetupInputs()
	{
		_actionLeft = $"p{PlayerId}_left";
		_actionRight = $"p{PlayerId}_right";
		_keyboard = new KeyboardInput(PlayerId);
		_controls = new BattleTank.Core.Rules.PlayerControls(_keyboard, PlayerId);
		_actionUp = $"p{PlayerId}_up";
		_actionDown = $"p{PlayerId}_down";
		_actionShoot = $"p{PlayerId}_shoot";
		_actionSkill = $"p{PlayerId}_skill";

		// Đăng ký cả Keycode và PhysicalKeycode để không bị lỗi layout bàn phím
		if (PlayerId == 1)
		{
			SetupActionKeys(_actionLeft, Key.A);
			SetupActionKeys(_actionRight, Key.D);
			SetupActionKeys(_actionUp, Key.W);
			SetupActionKeys(_actionDown, Key.S);
			SetupActionKeys(_actionShoot, Key.Space, Key.J);
			SetupActionKeys(_actionSkill, Key.E, Key.K);
		}
		else
		{
			SetupActionKeys(_actionLeft, Key.Left);
			SetupActionKeys(_actionRight, Key.Right);
			SetupActionKeys(_actionUp, Key.Up);
			SetupActionKeys(_actionDown, Key.Down);
			SetupActionKeys(_actionShoot, Key.Enter, Key.KpEnter);
			SetupActionKeys(_actionSkill, Key.Slash, Key.Kp0);
		}
	}

	private void SetupActionKeys(string action, params Key[] keys)
	{
		if (!InputMap.HasAction(action))
		{
			InputMap.AddAction(action);
		}
		else
		{
			InputMap.ActionEraseEvents(action);
		}

		foreach (var k in keys)
		{
			InputMap.ActionAddEvent(action, new InputEventKey { Keycode = k });
			InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = k });
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (IsDead) return;

		if (IsDowned)
		{
			ProcessDownedState(delta);
			return;
		}

		if (_overdriveTimer > 0f)
		{
			_overdriveTimer = Math.Max(0f, _overdriveTimer - (float)delta);
		}

		HandleMovement(delta);

		ApplyBushFade(delta);

		if (_controls.Activate(IsSkillReady))
		{
			ActivateSkill();
		}

		if (IsSkillActive)
		{
			ProcessSkill(delta);
		}

		// Bắn đạn (Sniper đang bắn tia Goku thì tạm ngưng bắn đạn thường)
		_cooldown -= delta;
		bool canShootNormal = !(IsSkillActive && Role == TankRole.Sniper);
		if (canShootNormal && _controls.Shoot(_cooldown))
		{
			Shoot();
			_cooldown = _overdriveTimer > 0f ? ShootCooldown * 0.6 : ShootCooldown;
		}

		QueueRedraw();
	}

	private void ApplyBushFade(double delta)
	{
		if (_sprite == null) return;

		float minDist = MinDistanceToTree();
		float target = (minDist < 24f) ? 0.35f : 1f;
		if (Math.Abs(target - _targetAlpha) > 0.05f)
			_targetAlpha = target;

		float current = _sprite.Modulate.A;
		if (Math.Abs(current - _targetAlpha) > 1e-5f)
			_sprite.Modulate = new Color(_sprite.Modulate.R, _sprite.Modulate.G,
				_sprite.Modulate.B, Mathf.MoveToward(current, _targetAlpha, (float)delta * 6f));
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

	private void HandleMovement(double delta)
	{
		// Khi Sniper đang bắn tia Goku: xoay mượt 360 độ theo hướng phím và di chuyển chậm
		if (IsSkillActive && Role == TankRole.Sniper)
		{
			const float turnSpeed = 5.5f; // rad/s (~315 độ/giây)
			_keyboard.FreeAim = true;
			var aim = _controls.Move();
			Vector2 aimDir = new(aim.X, aim.Y);
			if (aimDir != Vector2.Zero)
			{
				float currentAngle = _facing.Angle();
				float targetAngle = aimDir.Angle();
				float nextAngle = Mathf.RotateToward(currentAngle, targetAngle, turnSpeed * (float)delta);
				_facing = Vector2.FromAngle(nextAngle);
				if (_sprite != null)
				{
					_sprite.Rotation = nextAngle + Mathf.Pi / 2f;
				}
			}

			Velocity = aimDir.Normalized() * Speed * 0.55f;
			MoveAndSlide();
			return;
		}

		_keyboard.FreeAim = false;
		var movement = _controls.Move();
		_currentDir = new Vector2(movement.X, movement.Y);

		// 4. Cập nhật góc quay của SPRITE (không xoay CharacterBody2D để giữ thanh máu không bị lộn ngược)
		if (_currentDir != Vector2.Zero)
		{
			_facing = _currentDir;
			if (_sprite != null)
			{
				_sprite.Rotation = _facing.Angle() + Mathf.Pi / 2;
			}
		}

		float speedMult = _overdriveTimer > 0f ? 1.25f : 1f;
		if (IsSkillActive && Role == TankRole.Sniper) speedMult *= 0.55f;

		Velocity = _currentDir * Speed * speedMult;
		MoveAndSlide();
	}

	private void Shoot()
	{
		if (BulletScene == null) return;
		(GetTree().GetFirstNodeInGroup("audio_manager") as AudioManager)?.PlayShoot();

		if (Role == TankRole.Sniper)
		{
			SpawnPlayerBullet(_facing, Stats.BulletSpeed, 0f, Stats.BulletDamage, true, new Vector2(0.75f, 1.45f), new Color(0.55f, 0.95f, 1f));
		}
		else
		{
			float[] spread = { -0.18f, -0.06f, 0.06f, 0.18f };
			foreach (float angle in spread)
			{
				SpawnPlayerBullet(_facing.Rotated(angle), Stats.BulletSpeed, 135f, Stats.BulletDamage, false, new Vector2(0.85f, 0.75f), new Color(1f, 0.7f, 0.25f));
			}
		}
	}

	private void SpawnPlayerBullet(Vector2 dir, float speed, float maxRange, int damage, bool destroyEnemyBullets, Vector2 visualScale, Color tint)
	{
		var bullet = BulletScene.Instantiate<Bullet>();
		bullet.Direction = dir.Normalized();
		bullet.FromPlayer = true;
		bullet.Speed = speed;
		bullet.MaxRange = maxRange;
		bullet.Damage = damage;
		bullet.DestroyEnemyBullets = destroyEnemyBullets;
		bullet.VisualScale = visualScale;
		bullet.Tint = tint;
		bullet.OwnerPlayer = this;
		bullet.GlobalPosition = GlobalPosition + bullet.Direction * 8f;
		GetParent().AddChild(bullet);
	}

	public void AddRage(int amount)
	{
		if (IsDead || amount <= 0) return;
		CurrentRage = Math.Min(MaxRage, CurrentRage + amount);
		QueueRedraw();
	}

	public void Heal(int amount)
	{
		if (IsDead || amount <= 0) return;
		if (IsDowned)
		{
			Revive();
			return;
		}
		CurrentHp = Math.Min(MaxHp, CurrentHp + amount);
		EmitSignal(SignalName.PlayerHpChanged, PlayerId, CurrentHp, MaxHp);
		QueueRedraw();
	}

	public void ActivateOverdrive(float duration = 6f)
	{
		_overdriveTimer = Math.Max(_overdriveTimer, duration);
	}

	private void ActivateSkill()
	{
		CurrentRage = 0;
		IsSkillActive = true;
		_skillTimer = Stats.SkillDuration;
		_beamTickTimer = 0;
		GD.Print($"P{PlayerId} ({Role}) KÍCH HOẠT SKILL!");
		QueueRedraw();
	}

	private void ProcessSkill(double delta)
	{
		_skillTimer -= (float)delta;
		if (_skillTimer <= 0f)
		{
			IsSkillActive = false;
			_skillTimer = 0f;
			return;
		}

		if (Role == TankRole.Sniper)
		{
			_beamTickTimer -= delta;
			if (_beamTickTimer <= 0)
			{
				FireGokuBeamTick();
				_beamTickTimer += 0.10;
			}
		}
	}

	private void FireGokuBeamTick()
	{
		const float beamLength = 580f;
		const float beamHalfWidth = 16f;
		Vector2 origin = GlobalPosition;

		foreach (Node node in GetTree().GetNodesInGroup("enemies"))
		{
			if (node is not Node2D target) continue;

			if (target is not IEnemyTarget enemy) continue;
			float hitRadius = beamHalfWidth + enemy.HitRadius;
			if (!CollisionDetector.IsHitByBeam(new Vec2(origin.X, origin.Y), new Vec2(_facing.X, _facing.Y),
				new Vec2(target.GlobalPosition.X, target.GlobalPosition.Y), beamLength, hitRadius)) continue;

			enemy.TakeDamage(1, _facing, this);
		}

		foreach (Node node in GetTree().GetNodesInGroup("supply_crates"))
		{
			if (node is not SupplyCrate crate) continue;

			Vector2 toCrate = crate.GlobalPosition - origin;
			float forward = toCrate.Dot(_facing);
			if (forward >= 0f && forward <= beamLength && Mathf.Abs(toCrate.Cross(_facing)) <= beamHalfWidth + 8f)
			{
				crate.Hit(this);
			}
		}
	}

	public void TakeDamage(int damage)
	{
		if (IsDowned || IsDead || IsInvincible) return;

		CurrentHp = Math.Max(0, CurrentHp - damage);
		EmitSignal(SignalName.PlayerHpChanged, PlayerId, CurrentHp, MaxHp);

		if (CurrentHp <= 0)
		{
			if (GameConfig.IsSinglePlayer)
				DiePermanently();
			else
				EnterDownedState();
		}
		else if (_sprite != null)
		{
			_sprite.Modulate = Colors.Red;
			var tween = CreateTween();
			tween.TweenProperty(_sprite, "modulate", Colors.White, 0.2);
		}
	}

	private void EnterDownedState()
	{
		IsDowned = true;
		CurrentDownedTimer = DownedTimeLimit;
		ReviveProgress = 0f;
		Velocity = Vector2.Zero;
		_currentDir = Vector2.Zero;

		if (_sprite != null)
			_sprite.Modulate = new Color(0.4f, 0.4f, 0.4f, 0.9f);

		GD.Print($"P{PlayerId} BỊ HẠ GỤC! Cần đồng đội đến hồi sinh trong {DownedTimeLimit} giây!");
		EmitSignal(SignalName.PlayerDowned, PlayerId);
	}

	private void ProcessDownedState(double delta)
	{
		CurrentDownedTimer -= (float)delta;
		if (CurrentDownedTimer <= 0)
		{
			DiePermanently();
			return;
		}

		// Kiểm tra đồng đội ở gần để cứu
		bool teammateNearby = false;
		foreach (Node node in GetTree().GetNodesInGroup("players"))
		{
			if (node is PlayerTank other && other != this && !other.IsDowned && !other.IsDead)
			{
				float dist = GlobalPosition.DistanceTo(other.GlobalPosition);
				if (dist <= ReviveDistance)
				{
					teammateNearby = true;
					break;
				}
			}
		}

		if (teammateNearby)
		{
			ReviveProgress += (float)delta;
			if (ReviveProgress >= ReviveTimeRequired)
			{
				Revive();
				return;
			}
		}
		else
		{
			ReviveProgress = Math.Max(0, ReviveProgress - (float)delta * 0.8f);
		}

		QueueRedraw();
	}

	public void Revive()
	{
		IsDowned = false;
		CurrentHp = 1;
		ReviveProgress = 0f;

		if (_sprite != null)
			_sprite.Modulate = Colors.White;

		GD.Print($"P{PlayerId} ĐÃ ĐƯỢC HỒI SINH!");
		EmitSignal(SignalName.PlayerRevived, PlayerId);
		EmitSignal(SignalName.PlayerHpChanged, PlayerId, CurrentHp, MaxHp);
		QueueRedraw();
	}

	public void RespawnForNewWave()
	{
		if (!IsDead && !IsDowned) return;

		if (IsDowned)
		{
			Revive();
			return;
		}

		IsDead = false;
		IsDowned = false;
		CurrentHp = 1;
		ReviveProgress = 0f;
		GlobalPosition = PlayerId == 1 ? new Vector2(200f, 456f) : new Vector2(296f, 456f);
		Visible = true;
		SetPhysicsProcess(true);

		if (_sprite != null)
		{
			_sprite.Modulate = Colors.White;
		}

		GD.Print($"P{PlayerId} ĐƯỢC HỒI SINH SANG WAVE MỚI VỚI 1 MÁU!");
		EmitSignal(SignalName.PlayerRevived, PlayerId);
		EmitSignal(SignalName.PlayerHpChanged, PlayerId, CurrentHp, MaxHp);
		QueueRedraw();
	}

	private void DiePermanently()
	{
		IsDead = true;
		IsDowned = false;
		GD.Print($"P{PlayerId} ĐÃ TỬ TRẬN HOÀN TOÀN!");
		EmitSignal(SignalName.PlayerDied, PlayerId);
		Visible = false;
		SetPhysicsProcess(false);
	}

	public override void _Draw()
	{
		if (IsDead) return;

		// Vẽ khi bị hạ gục (Downed)
		if (IsDowned)
		{
			// Vòng phạm vi cứu
			DrawArc(Vector2.Zero, ReviveDistance, 0, Mathf.Tau, 24, new Color(1, 1, 0, 0.25f), 1f);

			// Thanh thời gian sống sót còn lại (đỏ)
			float barW = 16f;
			float timerRatio = CurrentDownedTimer / DownedTimeLimit;
			DrawRect(new Rect2(-barW / 2, -14, barW, 2), Colors.Black);
			DrawRect(new Rect2(-barW / 2, -14, barW * timerRatio, 2), Colors.Crimson);

			// Thanh tiến độ hồi sinh (xanh lục)
			if (ReviveProgress > 0)
			{
				float revRatio = ReviveProgress / ReviveTimeRequired;
				DrawRect(new Rect2(-barW / 2, -11, barW, 3), Colors.Black);
				DrawRect(new Rect2(-barW / 2, -11, barW * revRatio, 3), Colors.LimeGreen);
			}
			return;
		}

		// Khiên bất tử của Tanker
		if (IsInvincible)
		{
			float pulse = 0.5f + 0.5f * Mathf.Sin((float)Time.GetTicksMsec() * 0.012f);
			DrawCircle(Vector2.Zero, 14f, new Color(0.2f, 0.75f, 1f, 0.18f + 0.1f * pulse));
			DrawArc(Vector2.Zero, 14f, 0, Mathf.Tau, 24, new Color(0.4f, 0.9f, 1f, 0.9f), 1.8f);
		}

		// Tia năng lượng Goku 3s của Sniper
		if (IsSkillActive && Role == TankRole.Sniper)
		{
			float pulse = Mathf.Sin((float)Time.GetTicksMsec() * 0.025f) * 2f;
			Vector2 start = _facing * 10f;
			Vector2 end = _facing * 560f;
			DrawCircle(start, 6f + pulse * 0.5f, new Color(0.4f, 0.9f, 1f, 0.85f));
			DrawLine(start, end, new Color(0.15f, 0.65f, 1f, 0.45f), 14f + pulse);
			DrawLine(start, end, new Color(0.5f, 0.95f, 1f, 0.85f), 8f + pulse * 0.5f);
			DrawLine(start, end, Colors.White, 3.5f);
		}

		// Thanh máu luôn nằm ngay ngắn phía trên xe (không bị xoay)
		float pipW = 3.5f;
		float pipH = 2f;
		float spacing = 1f;
		float startX = -((MaxHp * pipW + (MaxHp - 1) * spacing) / 2f);

		for (int i = 0; i < MaxHp; i++)
		{
			Rect2 pipRect = new Rect2(startX + i * (pipW + spacing), -11, pipW, pipH);
			Color col = i < CurrentHp ? _playerColor : new Color(0.2f, 0.2f, 0.2f, 0.8f);
			DrawRect(pipRect, col);
		}

		// Thanh nộ mini màu xanh dương trên đầu xe
		float rageW = 20f;
		float rageH = 2.5f;
		Vector2 ragePos = new(-rageW / 2f, -15f);
		DrawRect(new Rect2(ragePos - new Vector2(0.5f, 0.5f), new Vector2(rageW + 1f, rageH + 1f)), Colors.Black);
		float rageRatio = (float)CurrentRage / MaxRage;
		if (rageRatio > 0f)
		{
			Color rageColor = IsSkillReady
				? new Color(0.35f, 0.95f, 1f)
				: new Color(0.15f, 0.55f, 1f);
			DrawRect(new Rect2(ragePos, new Vector2(rageW * rageRatio, rageH)), rageColor);
		}
	}
}
