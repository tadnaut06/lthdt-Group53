using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using BattleTank.Core.Exceptions;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;

namespace BattleTank.Core.Infrastructure
{
	public sealed class JsonSaveStorage : ISaveStorage
	{
		// Valid JSON numbers can overflow the target type (for example 1e999).
		private sealed class FiniteNumber<T> : JsonConverter<T> where T : struct, System.Numerics.IFloatingPointIeee754<T>
		{
			public override T Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
			{
				var value = JsonSerializer.Deserialize<T>(ref reader, JsonSerializerOptions.Default);
				return T.IsFinite(value) ? value : throw new JsonException("Giá trị vượt phạm vi số hữu hạn.");
			}

			public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
				JsonSerializer.Serialize(writer, value, JsonSerializerOptions.Default);
		}

		private static readonly JsonSerializerOptions JsonOpts = new()
		{
			Converters = { new FiniteNumber<float>(), new FiniteNumber<double>() },
			WriteIndented = true,
			PropertyNameCaseInsensitive = true
		};

		private static bool ValidWorld(SaveGameDTO dto)
		{
			if (dto.Version < 3)
				return dto.BrickCells == null && dto.Supplies == null && dto.Flights == null;
			if (!Enum.IsDefined(dto.Player1Role) || !Enum.IsDefined(dto.Player2Role)
				|| !dto.Players.Any(p => p?.PlayerId == 1)
				|| dto.Score < 0 || dto.ElapsedSeconds < 0 || dto.TotalKills < 0 || dto.BossesDefeated < 0
				|| (dto.Boss != null && (dto.IsIntermission || dto.CurrentWave is not (5 or 10))))
				return false;
			return dto.BrickCells is { Count: <= 1024 } && dto.BrickCells.All(i => i >= 0 && i < 1024)
				&& dto.Supplies is { Count: <= 256 } && dto.Supplies.All(s => s != null
					&& s.Reward is >= 0 and <= 3 && s.Remaining >= 0 && s.Remaining <= (s.Crate ? 1.1f : 18f))
				&& dto.Flights is { Count: <= 4096 } && dto.Flights.All(f => f != null && f.Distance >= 0
					&& f.Speed > 0 && f.Damage > 0 && f.Owner is >= 0 and <= 2 && (f.Range <= 0 || f.Distance < f.Range))
				&& dto.EnemyShotDelay is >= 0 and <= 1 && dto.Boss?.Left is not (< 0 or > 100);
		}

		private static void WriteAtomic(string path, string contents, bool rotateBackup = true)
		{
			string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try
			{
				File.WriteAllText(temp, contents);
				if (File.Exists(path)) File.Replace(temp, path, rotateBackup ? path + ".bak" : null);
				else File.Move(temp, path);
			}
			finally
			{
				if (File.Exists(temp)) File.Delete(temp);
			}
		}

		public bool HasSave(string slotPath) => !string.IsNullOrWhiteSpace(slotPath) && File.Exists(slotPath);

		public void SaveGame(SaveGameDTO dto, string slotPath)
		{
			if (dto == null) throw new ArgumentNullException(nameof(dto));
			if (string.IsNullOrWhiteSpace(slotPath)) throw new ArgumentException("Đường dẫn save rỗng.", nameof(slotPath));

			string dir = Path.GetDirectoryName(slotPath);
			if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

			// After loading the backup, keep it until the primary is readable again.
			bool rotateBackup = true;
			if (HasSave(slotPath) && HasSave(slotPath + ".bak"))
			{
				try { LoadGame(slotPath); }
				catch (SaveCorruptedException ex) when (ex.InnerException is null or JsonException)
				{
					rotateBackup = false;
				}
			}
			dto.SavedAtUtc = DateTime.UtcNow;
			WriteAtomic(slotPath, JsonSerializer.Serialize(dto, JsonOpts), rotateBackup);
		}

		public SaveGameDTO LoadGame(string slotPath)
		{
			if (!HasSave(slotPath))
				throw new SaveCorruptedException($"Không tìm thấy tệp lưu: {slotPath}");

			try
			{
				string json = File.ReadAllText(slotPath);
				var dto = JsonSerializer.Deserialize<SaveGameDTO>(json, JsonOpts);
				if (dto == null || dto.CurrentWave < (dto.IsIntermission ? 0 : 1)
					|| dto.CurrentWave > (dto.IsIntermission ? 9 : 10) || dto.Players == null || dto.Players.Count == 0
					|| dto.SpawnIndex < 0 || dto.Boss is { Hp: <= 0 } || dto.Boss?.Hp > dto.Boss?.MaxHp
					|| dto.Version is < 1 or > 3 || !ValidWorld(dto) || dto.EnemiesRemainingToSpawn < 0
					|| dto.Players.Any(p => p == null || p.PlayerId is < 1 or > 2 || p.Hp < 0 || p.Rage is < 0 or > 100
						|| p.Cooldown < 0 || p.SkillRemaining < 0 || p.OverdriveRemaining < 0 || !Enum.IsDefined(p.Role))
					|| dto.Players.Select(p => p.PlayerId).Distinct().Count() != dto.Players.Count
					|| dto.ActiveEnemies == null || dto.ActiveEnemies.Any(e => e == null || e.Hp <= 0 || !Enum.IsDefined(e.AiType))
					|| dto.DestroyedBaseBricks == null || dto.DestroyedBaseBricks.Any(c => c == null || c.Length != 2
						|| c[0] is < 13 or > 17 || c[1] is < 26 or > 30 || (c[0] == 15 && c[1] == 28)))
					throw new SaveCorruptedException("Dữ liệu tệp lưu không hợp lệ hoặc bị hỏng.");
				// Old saves did not distinguish a cleared wave from an empty battlefield.
				if (dto.Version == 1 && dto.CurrentWave < 10 && dto.EnemiesRemainingToSpawn == 0
					&& dto.ActiveEnemies?.Count == 0 && (dto.CurrentWave != 5 || dto.BossesDefeated > 0))
				{
					dto.IsIntermission = true;
					dto.IntermissionRemaining = 3;
				}
				return dto;
			}
			catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
			{
				throw new SaveCorruptedException("Tệp lưu JSON bị lỗi định dạng.", ex);
			}
		}

		public List<HighScoreEntry> LoadHighScores(string path)
		{
			if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
				return new List<HighScoreEntry>();

			try
			{
				string json = File.ReadAllText(path);
				var entries = JsonSerializer.Deserialize<List<HighScoreEntry>>(json, JsonOpts);
				if (entries == null || entries.Any(e => e == null || e.Score < 0))
					throw new SaveCorruptedException("Bảng điểm không hợp lệ.");
				return entries;
			}
			catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
			{
				throw new SaveCorruptedException("Tệp HighScore JSON bị lỗi định dạng.", ex);
			}
		}

		public void SaveHighScores(List<HighScoreEntry> entries, string path)
		{
			if (string.IsNullOrWhiteSpace(path)) return;
			string dir = Path.GetDirectoryName(path);
			if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

			var top = Rules.Leaderboard.Rank(entries ?? new List<HighScoreEntry>());

			WriteAtomic(path, JsonSerializer.Serialize(top, JsonOpts));
		}
	}

	public static class JsonConfigLoader
	{
		private static readonly JsonSerializerOptions JsonOpts = new()
		{
			PropertyNameCaseInsensitive = true
		};

		private static bool ValidRole(RoleStatsConfig role) =>
			role != null && role.MaxHp > 0 && role.Speed > 0 && role.ShootCooldown > 0
			&& role.BulletDamage > 0 && role.BulletSpeed > 0 && role.SkillDuration > 0;

		public static GameBalanceConfig LoadBalanceConfig(string path)
		{
			if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
				return new GameBalanceConfig();

			try
			{
				string json = File.ReadAllText(path);
				var cfg = JsonSerializer.Deserialize<GameBalanceConfig>(json, JsonOpts);
				if (cfg == null || cfg.BaseMaxHp <= 0 || !ValidRole(cfg.Sniper) || !ValidRole(cfg.Tanker)
					|| cfg.MiniBossHp < 1 || cfg.FinalBossHp < 1 || cfg.MiniBossSpeed <= 0 || cfg.FinalBossSpeed <= 0
					|| cfg.EnemyBaseHp <= 0 || cfg.EnemyBaseSpeed <= 0)
					throw new InvalidLevelDataException("Thông số cân bằng trong config.json không hợp lệ.");
				return cfg;
			}
			catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
			{
				throw new InvalidLevelDataException("Tệp config.json sai định dạng JSON.", ex);
			}
		}

		public static List<LevelConfig> LoadLevels(string path)
		{
			if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
				throw new InvalidLevelDataException($"Không tìm thấy tệp màn chơi: {path}");

			try
			{
				string json = File.ReadAllText(path);
				var levels = JsonSerializer.Deserialize<List<LevelConfig>>(json, JsonOpts);
				if (levels == null || levels.Count != 10 || levels.Any(l => l == null)
					|| levels.Select(l => l.Wave).Distinct().Count() != 10)
					throw new InvalidLevelDataException("Cần đủ 10 wave, không trùng số.");

				foreach (var lv in levels)
				{
					if (lv.Wave is < 1 or > 10 || lv.ArenaIndex is < 1 or > 7 || lv.SpawnInterval <= 0
						|| lv.CoopEnemyCount <= 0 || lv.SingleEnemyCount <= 0 || lv.IsBossWave != (lv.Wave is 5 or 10)
						|| lv.IsFinalBoss != (lv.Wave == 10))
						throw new InvalidLevelDataException($"Dữ liệu màn Wave {lv.Wave} không hợp lệ.");
				}
				return levels;
			}
			catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
			{
				throw new InvalidLevelDataException("Tệp levels.json sai định dạng JSON.", ex);
			}
		}
	}
}
