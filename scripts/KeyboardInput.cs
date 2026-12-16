using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;
using Godot;

internal sealed class KeyboardInput : IInputProvider
{
	private readonly string _actionLeft, _actionRight, _actionUp, _actionDown, _actionShoot, _actionSkill;
	private readonly int _id;
	private Vec2 _held;
	public bool FreeAim { get; set; }

	public KeyboardInput(int id)
	{
		_id = id;
		_actionLeft = $"p{id}_left";
		_actionRight = $"p{id}_right";
		_actionUp = $"p{id}_up";
		_actionDown = $"p{id}_down";
		_actionShoot = $"p{id}_shoot";
		_actionSkill = $"p{id}_skill";
	}

	public bool IsShootPressed(int playerId) => playerId == _id && Input.IsActionPressed(_actionShoot);
	public bool IsSkillJustPressed(int playerId) => playerId == _id && Input.IsActionJustPressed(_actionSkill);

	public Vec2 GetMoveInput(int playerId)
	{
		if (playerId != _id) return Vec2.Zero;
		if (FreeAim)
		{
			var aim = Input.GetVector(_actionLeft, _actionRight, _actionUp, _actionDown);
			return new Vec2(aim.X, aim.Y);
		}
		// 1. Nhận hướng mới nhất vừa được nhấn (phản hồi tức thì, không bị kẹt trục)
		if (Input.IsActionJustPressed(_actionUp)) _held = Vec2.Up;
		else if (Input.IsActionJustPressed(_actionDown)) _held = Vec2.Down;
		else if (Input.IsActionJustPressed(_actionLeft)) _held = Vec2.Left;
		else if (Input.IsActionJustPressed(_actionRight)) _held = Vec2.Right;

		// 2. Kiểm tra hướng hiện tại có còn được giữ không
		bool isStillHeld = false;
		if (_held == Vec2.Up && Input.IsActionPressed(_actionUp)) isStillHeld = true;
		else if (_held == Vec2.Down && Input.IsActionPressed(_actionDown)) isStillHeld = true;
		else if (_held == Vec2.Left && Input.IsActionPressed(_actionLeft)) isStillHeld = true;
		else if (_held == Vec2.Right && Input.IsActionPressed(_actionRight)) isStillHeld = true;

		// 3. Nếu hướng hiện tại bị nhả, chuyển sang hướng nào khác đang được giữ
		if (!isStillHeld)
		{
			if (Input.IsActionPressed(_actionUp)) _held = Vec2.Up;
			else if (Input.IsActionPressed(_actionDown)) _held = Vec2.Down;
			else if (Input.IsActionPressed(_actionLeft)) _held = Vec2.Left;
			else if (Input.IsActionPressed(_actionRight)) _held = Vec2.Right;
			else _held = Vec2.Zero;
		}

		return _held;
	}
}
