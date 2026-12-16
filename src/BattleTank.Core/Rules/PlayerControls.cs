using System;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;

namespace BattleTank.Core.Rules;

public sealed class PlayerControls
{
	private readonly IInputProvider _input;
	private readonly int _id;

	public PlayerControls(IInputProvider input, int playerId)
	{
		if (playerId is not (1 or 2)) throw new ArgumentOutOfRangeException(nameof(playerId));
		_input = input ?? throw new ArgumentNullException(nameof(input));
		_id = playerId;
	}

	public Vec2 Move() => _input.GetMoveInput(_id).Normalized();
	public bool Shoot(double cooldown) => cooldown <= 0 && _input.IsShootPressed(_id);
	public bool Activate(bool ready) => ready && _input.IsSkillJustPressed(_id);
}
