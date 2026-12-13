using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using BattleTank.Core.Exceptions;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;

namespace BattleTank.Core.Infrastructure
{
	public sealed class JsonSaveStorage : ISaveStorage
	{
		private static readonly JsonSerializerOptions JsonOpts = new()
		{
			WriteIndented = true,
			PropertyNameCaseInsensitive = true
		};

		public bool HasSave(string slotPath) => !string.IsNullOrWhiteSpace(slotPath) && File.Exists(slotPath);

		public void SaveGame(SaveGameDTO dto, string slotPath)
		{
			if (dto == null) throw new ArgumentNullException(nameof(dto));
			if (string.IsNullOrWhiteSpace(slotPath)) throw new ArgumentException("Đường dẫn save rỗng.", nameof(slotPath));

			string dir = Path.GetDirectoryName(slotPath);
			if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

			dto.SavedAtUtc = DateTime.UtcNow;
			File.WriteAllText(slotPath, JsonSerializer.Serialize(dto, JsonOpts));
		}

		public SaveGameDTO LoadGame(string slotPath)
		{
			if (!HasSave(slotPath))
				throw new SaveCorruptedException($"Không tìm thấy tệp lưu: {slotPath}");

			try
			{
				string json = File.ReadAllText(slotPath);
				var dto = JsonSerializer.Deserialize<SaveGameDTO>(json, JsonOpts);
				if (dto == null || dto.CurrentWave < 1 || dto.CurrentWave > 10 || dto.Players == null || dto.Players.Count == 0)
					throw new SaveCorruptedException("Dữ liệu tệp lưu không hợp lệ hoặc bị hỏng.");
				return dto;
			}
			catch (JsonException ex)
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
				return JsonSerializer.Deserialize<List<HighScoreEntry>>(json, JsonOpts) ?? new List<HighScoreEntry>();
			}
			catch (JsonException ex)
			{
				throw new SaveCorruptedException("Tệp HighScore JSON bị lỗi định dạng.", ex);
			}
		}

		public void SaveHighScores(List<HighScoreEntry> entries, string path)
		{
			if (string.IsNullOrWhiteSpace(path)) return;
			string dir = Path.GetDirectoryName(path);
			if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

			var top = (entries ?? new List<HighScoreEntry>())
				.OrderByDescending(e => e.Score)
				.ThenByDescending(e => e.WaveReached)
				.Take(10)
				.ToList();

			File.WriteAllText(path, JsonSerializer.Serialize(top, JsonOpts));
		}
	}

	public static class JsonConfigLoader
	{
		private static readonly JsonSerializerOptions JsonOpts = new()
		{
			PropertyNameCaseInsensitive = true
		};

		public static GameBalanceConfig LoadBalanceConfig(string path)
		{
			if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
				return new GameBalanceConfig();

			try
			{
				string json = File.ReadAllText(path);
				var cfg = JsonSerializer.Deserialize<GameBalanceConfig>(json, JsonOpts);
				if (cfg == null || cfg.BaseMaxHp <= 0 || cfg.Sniper.Speed <= 0 || cfg.Tanker.Speed <= 0)
					throw new InvalidLevelDataException("Thông số cân bằng trong config.json không hợp lệ.");
				return cfg;
			}
			catch (JsonException ex)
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
				if (levels == null || levels.Count == 0)
					throw new InvalidLevelDataException("Danh sách màn chơi trong levels.json rỗng.");

				foreach (var lv in levels)
				{
					if (lv.Wave < 1 || lv.ArenaIndex < 1 || lv.CoopEnemyCount <= 0 || lv.SingleEnemyCount <= 0)
						throw new InvalidLevelDataException($"Dữ liệu màn Wave {lv.Wave} không hợp lệ.");
				}
				return levels;
			}
			catch (JsonException ex)
			{
				throw new InvalidLevelDataException("Tệp levels.json sai định dạng JSON.", ex);
			}
		}
	}
}
