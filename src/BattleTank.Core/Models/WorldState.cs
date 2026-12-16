namespace BattleTank.Core.Models;

public sealed class SavedSupply
{
	public bool Crate { get; set; }
	public int Reward { get; set; }
	public float X { get; set; }
	public float Y { get; set; }
	public float Remaining { get; set; }
	public ulong RandomState { get; set; }
}

public sealed class SavedFlight
{
	public float X { get; set; }
	public float Y { get; set; }
	public float Dx { get; set; }
	public float Dy { get; set; }
	public float Speed { get; set; }
	public float Range { get; set; }
	public float Distance { get; set; }
	public float ScaleX { get; set; }
	public float ScaleY { get; set; }
	public int Damage { get; set; }
	public int Owner { get; set; }
	public uint Tint { get; set; }
	public bool Friendly { get; set; }
	public bool Piercing { get; set; }
	public bool Regular { get; set; }
}
