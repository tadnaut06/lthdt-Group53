using BattleTank.Core.Models;

/// <summary>
/// Lưu cấu hình chế độ chơi, đường dẫn dữ liệu tương đối và trạng thái Load Save.
/// </summary>
public static class GameConfig
{
	private static string Resolve(string relative) => Godot.OS.HasFeature("editor")
		? Godot.ProjectSettings.GlobalizePath("res://" + relative)
		: System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Godot.OS.GetExecutablePath())!, relative);

	public static string ConfigPath => Resolve("Data/config.json");
	public static string LevelsPath => Resolve("Data/levels.json");
	public static string SaveSlotPath => Resolve("Data/saves/save_slot_1.json");
	public static string HighScoresPath => Resolve("Data/highscores.json");

	public static bool ModeSelected { get; set; } = false;
	public static bool IsSinglePlayer { get; set; } = false;
	public static TankRole Player1Role { get; set; } = TankRole.Sniper;
	public static TankRole Player2Role { get; set; } = TankRole.Tanker;
	public static SaveGameDTO PendingLoadSave { get; set; } = null;
}
