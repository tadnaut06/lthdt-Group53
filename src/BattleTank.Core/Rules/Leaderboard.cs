using System;
using System.Collections.Generic;
using System.Linq;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;

namespace BattleTank.Core.Rules;

public sealed class Leaderboard
{
	private readonly IScoreStorage _storage;
	private readonly string _path;

	public Leaderboard(IScoreStorage storage, string path)
	{
		_storage = storage ?? throw new ArgumentNullException(nameof(storage));
		_path = path;
	}

	public static List<HighScoreEntry> Rank(IEnumerable<HighScoreEntry> entries) =>
		entries.OrderByDescending(e => e.Score).ThenByDescending(e => e.WaveReached).Take(10).ToList();

	public List<HighScoreEntry> Read() => Rank(_storage.LoadHighScores(_path));

	public void Record(HighScoreEntry entry)
	{
		var entries = Read();
		entries.Add(entry);
		_storage.SaveHighScores(Rank(entries), _path);
	}
}
