using Godot;

/// <summary>
/// Final boss wave 10 - "Eagle Reaper".
///
/// 3 phase theo lượng máu:
///   Phase 1 (>66%): lượn quanh sân, bắn vòng đạn tròn 360 độ.
///   Phase 2 (33-66%): bắn chùm 3 viên nhắm thẳng người chơi + gọi lính nhỏ.
///   Phase 3 (<33%): cuồng nộ, di chuyển nhanh hơn, bắn xoắn ốc liên tục hai nòng đối xứng.
/// </summary>
public partial class EagleReaper : BossTank
{
	[Export] public float MoveSpeed = 60f;
	[Export] public PackedScene MinionScene;
	[Export] public int MinionsPerSummon = 1;
	[Export] public int MaxMinionsAlive = 4;

	private int _phase = 1;
	private Vector2 _moveDir = Vector2.Right;
	private double _shootTimer = 1.5;
	private double _summonTimer = 7.0;
	private double _directionTimer = 1.5;
	private double _burstTimer;
	private int _burstLeft;
	private float _spiral;
	private Vector2 _aim = Vector2.Down;

	internal override void ConfigureSpeed(float speed) => MoveSpeed = speed;

	internal override void CaptureBehaviour(BattleTank.Core.Models.SavedBossDTO d)
	{
		d.RandomState = Rng.State;
		d.Shoot = _shootTimer;
		d.Turn = _directionTimer;
		d.Burst = _burstTimer;
		d.Left = _burstLeft;
		d.Phase = _phase;
		d.Summon = _summonTimer;
		d.Spiral = _spiral;
		d.DirX = _moveDir.X;
		d.DirY = _moveDir.Y;
		d.FacingX = Facing.X;
		d.FacingY = Facing.Y;
		d.AimX = _aim.X;
		d.AimY = _aim.Y;
	}

	internal override void RestoreBehaviour(BattleTank.Core.Models.SavedBossDTO d)
	{
		Rng.State = d.RandomState;
		_shootTimer = d.Shoot;
		_directionTimer = d.Turn;
		_burstTimer = d.Burst;
		_burstLeft = d.Left;
		_phase = d.Phase;
		_summonTimer = d.Summon;
		_spiral = d.Spiral;
		_moveDir = new Vector2(d.DirX, d.DirY);
		Facing = new Vector2(d.FacingX, d.FacingY);
		_aim = new Vector2(d.AimX, d.AimY);
		FaceTowards(Facing);
	}

	protected override void BossReady()
	{
		_moveDir = Rng.Randf() < 0.5f ? Vector2.Left : Vector2.Right;
		FaceTowards(Vector2.Down);
	}

	protected override void Think(double delta)
	{
		int phase = PhaseForHp();
		if (phase != _phase) EnterPhase(phase);

		UpdateAim();

		// Lượn ngang dọc sân, đổi hướng liên tục
		_directionTimer -= delta;
		if (_directionTimer <= 0)
		{
			_moveDir = new Vector2(Rng.Randf() < 0.5f ? -1f : 1f, Rng.RandfRange(-0.45f, 0.45f)).Normalized();
			_directionTimer = Rng.RandfRange(1.1f, 1.9f);
		}

		Velocity = _moveDir * MoveSpeed * (1f + 0.5f * (_phase - 1));
		if (MoveAndSlide())
		{
			_moveDir = new Vector2(-_moveDir.X, _moveDir.Y + Rng.RandfRange(-0.4f, 0.4f)).Normalized();
		}

		// Chùm đạn nhắm thẳng (phase 2 trở đi)
		if (_burstLeft > 0)
		{
			_burstTimer -= delta;
			if (_burstTimer <= 0)
			{
				SpawnBullet(_aim, 280f, new Color(1f, 0.5f, 0.9f));
				_burstLeft--;
				_burstTimer = 0.12;
			}
		}

		// Gọi viện binh (phase 2 trở đi)
		if (_phase >= 2)
		{
			_summonTimer -= delta;
			if (_summonTimer <= 0)
			{
				_summonTimer = _phase >= 3 ? 7.0 : 9.0;
				if (GetTree().GetNodesInGroup("enemies").Count < MaxMinionsAlive)
				{
					for (int i = 0; i < MinionsPerSummon; i++)
					{
						SpawnMinion(MinionScene, 48f, 55f);
					}
				}
			}
		}

		_shootTimer -= delta;
		if (_shootTimer > 0) return;

		switch (_phase)
		{
			case 1:
				FireRing(10, 210f);
				_shootTimer = 2.4;
				break;
			case 2:
				_burstLeft = 3;
				_burstTimer = 0;
				_shootTimer = 1.9;
				break;
			default:
				_spiral += 0.55f;
				SpawnBullet(Vector2.FromAngle(_spiral), 300f, new Color(1f, 0.35f, 0.35f));
				SpawnBullet(Vector2.FromAngle(_spiral + Mathf.Pi), 300f, new Color(1f, 0.35f, 0.35f));
				_shootTimer = 0.16;
				break;
		}
	}

	private int PhaseForHp()
	{
		float ratio = MaxHp > 0 ? (float)CurrentHp / MaxHp : 0f;
		if (ratio > 0.66f) return 1;
		if (ratio > 0.33f) return 2;
		return 3;
	}

	private void EnterPhase(int phase)
	{
		_phase = phase;
		GD.Print($"{BossName} CHUYỂN SANG PHASE {phase}!");

		if (phase == 2)
		{
			_shootTimer = 0.8;
			_summonTimer = 1.0;
		}
		else if (phase >= 3)
		{
			_shootTimer = 0.4;
		}
	}

	private void UpdateAim()
	{
		PlayerTank target = FindNearestPlayer();
		if (target != null)
		{
			_aim = (target.GlobalPosition - GlobalPosition).Normalized();
			FaceTowards(_aim);
		}
	}

	private void FireRing(int count, float speed)
	{
		for (int i = 0; i < count; i++)
		{
			float angle = Mathf.Tau * i / count;
			SpawnBullet(Vector2.FromAngle(angle), speed, new Color(1f, 0.45f, 0.75f));
		}
	}
}
