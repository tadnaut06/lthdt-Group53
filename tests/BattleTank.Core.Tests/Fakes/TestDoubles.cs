using System.Collections.Generic;
using BattleTank.Core.Exceptions;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;

namespace BattleTank.Core.Tests.Fakes
{
	public sealed class FakeInputProvider : IInputProvider
	{
		public Dictionary<int, Vec2> MoveInputs { get; } = new();
		public Dictionary<int, bool> ShootInputs { get; } = new();
		public Dictionary<int, bool> SkillInputs { get; } = new();

		public Vec2 GetMoveInput(int playerId) => MoveInputs.TryGetValue(playerId, out var v) ? v : Vec2.Zero;
		public bool IsShootPressed(int playerId) => ShootInputs.TryGetValue(playerId, out var b) && b;
		public bool IsSkillJustPressed(int playerId) => SkillInputs.TryGetValue(playerId, out var b) && b;
	}

	public sealed class InMemorySaveStorage : ISaveStorage
	{
		private readonly Dictionary<string, SaveGameDTO> _saves = new();
		private readonly Dictionary<string, List<HighScoreEntry>> _scores = new();

		public bool HasSave(string slotPath) => _saves.ContainsKey(slotPath);

		public void SaveGame(SaveGameDTO dto, string slotPath) => _saves[slotPath] = dto;

		public SaveGameDTO LoadGame(string slotPath)
		{
			if (!_saves.TryGetValue(slotPath, out var dto))
				throw new SaveCorruptedException($"Missing slot {slotPath}");
			return dto;
		}

		public List<HighScoreEntry> LoadHighScores(string path)
			=> _scores.TryGetValue(path, out var list) ? new List<HighScoreEntry>(list) : new List<HighScoreEntry>();

		public void SaveHighScores(List<HighScoreEntry> entries, string path)
			=> _scores[path] = new List<HighScoreEntry>(entries);
	}
}
