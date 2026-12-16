using System;
using Godot;
using BattleTank.Core.Entities;
using BattleTank.Core.Models;

public partial class EagleBase : StaticBody2D
{
	[Signal] public delegate void BaseDestroyedEventHandler();
	[Signal] public delegate void BaseDamagedEventHandler(int currentHp, int maxHp);

	[Export] public int MaxHp = 10;
	private BaseCore _model;
	public int CurrentHp => _model?.CurrentHp ?? MaxHp;
	public bool IsDestroyed => CurrentHp <= 0;

	private Sprite2D _sprite;

	public void Configure(int hp)
	{
		MaxHp = Math.Max(1, hp);
		_model = new BaseCore(MaxHp, new Vec2(GlobalPosition.X, GlobalPosition.Y));
		QueueRedraw();
	}

	public override void _Ready()
	{
		Configure(MaxHp);
		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		if (_sprite != null)
		{
			_sprite.Texture = null;
			_sprite.Draw += () =>
			{
				_sprite.DrawRect(new Rect2(-8, -8, 16, 16), new Color("#101525"));
				UiEagleEmblem.Paint(_sprite, new Vector2(-9, -9), 1f);
			};
		}
		QueueRedraw();
	}

	public void TakeDamage(int damage)
	{
		if (IsDestroyed) return;

		_model.TakeDamage(damage);
		EmitSignal(SignalName.BaseDamaged, CurrentHp, MaxHp);
		QueueRedraw();

		if (_sprite != null)
		{
			// Hiệu ứng nháy đỏ khi bị thương
			_sprite.Modulate = Colors.Red;
			var tween = CreateTween();
			tween.TweenProperty(_sprite, "modulate", IsDestroyed ? Colors.DarkSlateGray : Colors.White, 0.2);
		}

		if (IsDestroyed)
		{
			GD.Print("ĐẠI BÀNG ĐÃ BỊ PHÁ HỦY! GAME OVER!");
			EmitSignal(SignalName.BaseDestroyed);
		}
	}

	public void Repair(int amount)
	{
		if (IsDestroyed) return;
		_model.Repair(amount);
		EmitSignal(SignalName.BaseDamaged, CurrentHp, MaxHp);
		QueueRedraw();
	}

	public override void _Draw()
	{
		// Vẽ thanh máu pixel nhỏ trên đầu Đại Bàng
		if (IsDestroyed) return;

		float barWidth = 16f;
		float barHeight = 2.5f;
		Vector2 barPos = new Vector2(-barWidth / 2, -12);

		// Nền đen
		DrawRect(new Rect2(barPos, new Vector2(barWidth, barHeight)), Colors.Black);

		// Phần máu còn lại
		float hpRatio = (float)CurrentHp / MaxHp;
		Color hpColor = hpRatio > 0.5f ? Colors.Green : (hpRatio > 0.25f ? Colors.Orange : Colors.Red);
		DrawRect(new Rect2(barPos, new Vector2(barWidth * hpRatio, barHeight)), hpColor);
	}
}
