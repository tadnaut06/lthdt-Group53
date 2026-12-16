using System;

namespace BattleTank.Core.Models
{
	public enum CoreGameState
	{
		Menu,
		WaveActive,
		Intermission,
		Paused,
		Victory,
		GameOver
	}

	public enum CoreTankRole
	{
		Sniper,
		Tanker
	}

	public enum CoreTileType
	{
		Empty,
		Brick,
		Steel,
		Water,
		Tree
	}

	public enum CoreSupplyReward
	{
		Rage,
		Heal,
		RepairBase,
		Overdrive
	}

	public enum EnemyAIType
	{
		BaseHunter,
		PlayerChaser,
		Flanker,
		Sentinel
	}

	public readonly struct Vec2 : IEquatable<Vec2>
	{
		public float X { get; }
		public float Y { get; }

		public static readonly Vec2 Zero = new(0f, 0f);
		public static readonly Vec2 Up = new(0f, -1f);
		public static readonly Vec2 Down = new(0f, 1f);
		public static readonly Vec2 Left = new(-1f, 0f);
		public static readonly Vec2 Right = new(1f, 0f);

		public Vec2(float x, float y)
		{
			X = x;
			Y = y;
		}

		public float Length() => MathF.Sqrt(X * X + Y * Y);
		public float DistanceTo(Vec2 other) => new Vec2(other.X - X, other.Y - Y).Length();
		public float Dot(Vec2 other) => X * other.X + Y * other.Y;
		public float Cross(Vec2 other) => X * other.Y - Y * other.X;

		public Vec2 Normalized()
		{
			float len = Length();
			return len > 1e-6f ? new Vec2(X / len, Y / len) : Zero;
		}

		public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
		public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
		public static Vec2 operator *(Vec2 a, float s) => new(a.X * s, a.Y * s);
		public static Vec2 operator -(Vec2 a) => new(-a.X, -a.Y);

		public bool Equals(Vec2 other) => MathF.Abs(X - other.X) < 1e-5f && MathF.Abs(Y - other.Y) < 1e-5f;
		public override bool Equals(object obj) => obj is Vec2 other && Equals(other);
		public override int GetHashCode() => HashCode.Combine(X, Y);
		public static bool operator ==(Vec2 a, Vec2 b) => a.Equals(b);
		public static bool operator !=(Vec2 a, Vec2 b) => !a.Equals(b);
	}
}
