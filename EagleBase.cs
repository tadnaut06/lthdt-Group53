using System;
using Godot;

public partial class EagleBase : StaticBody2D
{
	[Signal] public delegate void BaseDestroyedEventHandler();
	[Signal] public delegate void BaseDamagedEventHandler(int currentHp, int maxHp);

	[Export] public int MaxHp = 10;
	public int CurrentHp { get; private set; }
	public bool IsDestroyed => CurrentHp <= 0;

	private Sprite2D _sprite;

	public override void _Ready()
	{
		CurrentHp = MaxHp;
		_sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
		QueueRedraw();
	}

	public void TakeDamage(int damage)
	{
		if (IsDestroyed) return;

		CurrentHp = Math.Max(0, CurrentHp - damage);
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
		CurrentHp = Math.Min(MaxHp, CurrentHp + amount);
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
