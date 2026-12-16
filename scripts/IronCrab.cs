using Godot;

/// <summary>
/// Mini boss wave 5 - "Iron Crab".
///
/// Cơ chế giáp hướng:
///   - Mặt trước: giáp dày, chỉ ăn 1 sát thương mỗi viên (ChipDamage) => vẫn hạ được
///     nếu kiên trì bắn trực diện, không bị kẹt wave khi người chơi không vòng ra sau.
///   - Hai hông: sát thương thường.
///   - Lưng: sát thương x3 (RearMultiplier) => vòng ra sau luôn là cách nhanh nhất.
/// Đạn bay cùng chiều Facing nghĩa là trúng lưng; ngược chiều là trúng giáp trước.
/// Còn 50% HP: nổi giận, đổi hướng nhanh hơn và gọi 1 lính nhỏ.
/// </summary>
public partial class IronCrab : BossTank
{
	[Export] public float MoveSpeed = 47f;
	[Export] public int ChipDamage = 1;
	[Export] public int RearMultiplier = 3;
	[Export] public PackedScene MinionScene;
	[Export] public int MinionsOnEnrage = 1;

	private static readonly Color ArmorSpark = new(0.9f, 0.95f, 1f);

	private Vector2 _moveDir = Vector2.Down;
	private double _shootTimer = 1.6;
	private double _turnTimer = 2.0;
	private double _volleyGap;
	private int _volleyLeft;
	private bool _enraged;

	internal override void ConfigureSpeed(float speed) => MoveSpeed = speed;

	internal override void CaptureBehaviour(BattleTank.Core.Models.SavedBossDTO d)
	{
		d.RandomState = Rng.State;
		d.Shoot = _shootTimer;
		d.Turn = _turnTimer;
		d.Burst = _volleyGap;
		d.Left = _volleyLeft;
		d.Enraged = _enraged;
		d.DirX = _moveDir.X;
		d.DirY = _moveDir.Y;
		d.FacingX = Facing.X;
		d.FacingY = Facing.Y;
	}

	internal override void RestoreBehaviour(BattleTank.Core.Models.SavedBossDTO d)
	{
		Rng.State = d.RandomState;
		_shootTimer = d.Shoot;
		_turnTimer = d.Turn;
		_volleyGap = d.Burst;
		_volleyLeft = d.Left;
		_enraged = d.Enraged;
		_moveDir = new Vector2(d.DirX, d.DirY);
		Facing = new Vector2(d.FacingX, d.FacingY);
		FaceTowards(Facing);
	}

	protected override void BossReady()
	{
		_enraged = CurrentHp <= MaxHp / 2;
		FaceTowards(Vector2.Down);
		_moveDir = Vector2.Down;
	}

	protected override void Think(double delta)
	{
		// Đang bắn dở một loạt đạn
		if (_volleyLeft > 0)
		{
			_volleyGap -= delta;
			if (_volleyGap <= 0)
			{
				SpawnBullet(Facing.Rotated(Rng.RandfRange(-0.16f, 0.16f)), 260f, new Color(1f, 0.6f, 0.2f));
				_volleyLeft--;
				_volleyGap = 0.12;
			}
		}

		// Định kỳ xoay giáp về phía mục tiêu (đủ chậm để người chơi kịp vòng ra sau)
		_turnTimer -= delta;
		if (_turnTimer <= 0)
		{
			FaceTowardsPlayerOrBase();
			_moveDir = Facing;
			_turnTimer = _enraged ? Rng.RandfRange(1.9f, 2.6f) : Rng.RandfRange(2.5f, 3.4f);
		}

		Velocity = _moveDir * MoveSpeed * (_enraged ? 1.3f : 1.0f);
		if (MoveAndSlide())
		{
			_moveDir = RandomDir();
			_turnTimer = 0.6;
		}

		_shootTimer -= delta;
		if (_shootTimer <= 0)
		{
			_volleyLeft = _enraged ? 5 : 3;
			_volleyGap = 0;
			_shootTimer = _enraged ? 1.6 : 2.2;
		}
	}

	public override void TakeDamage(int damage, Vector2 hitDirection, PlayerTank attacker = null)
	{
		if (IsDefeated || damage <= 0) return;

		// dot > 0: đạn bay cùng chiều Facing => trúng lưng (điểm yếu, x3)
		// dot < 0: trúng mặt giáp trước => chỉ còn ChipDamage
		float dot = hitDirection.Normalized().Dot(Facing);
		if (dot < -0.5f)
		{
			ApplyDamage(ChipDamage, attacker);
			Flash(ArmorSpark);
		}
		else
		{
			ApplyDamage(dot > 0.5f ? damage * RearMultiplier : damage, attacker);
		}

		if (!_enraged && !IsDefeated && CurrentHp <= MaxHp / 2)
		{
			Enrage();
		}
	}

	private void Enrage()
	{
		_enraged = true;
		_turnTimer = Mathf.Min((float)_turnTimer, 1.2f);
		GD.Print("IRON CRAB NỔI GIẬN: gọi viện binh, bắn nhanh hơn!");

		for (int i = 0; i < MinionsOnEnrage; i++)
		{
			SpawnMinion(MinionScene, 44f, 50f);
		}
	}

	private Vector2 RandomDir() => Vector2.Down.Rotated(Rng.RandiRange(0, 3) * Mathf.Pi / 2f);
}
