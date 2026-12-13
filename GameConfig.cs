using BattleTank.Core.Models;

/// <summary>
/// Lưu cấu hình chế độ chơi, đường dẫn dữ liệu tương đối và trạng thái Load Save.
/// </summary>
public static class GameConfig
{
	public const string ConfigPath = "Data/config.json";
	public const string LevelsPath = "Data/levels.json";
	public const string SaveSlotPath = "Data/saves/save_slot_1.json";
	public const string HighScoresPath = "Data/highscores.json";

	public static bool ModeSelected { get; set; } = false;
	public static bool IsSinglePlayer { get; set; } = false;
	public static PlayerTank.TankRole Player1Role { get; set; } = PlayerTank.TankRole.Sniper;
	public static PlayerTank.TankRole Player2Role { get; set; } = PlayerTank.TankRole.Tanker;
	public static SaveGameDTO PendingLoadSave { get; set; } = null;
}
