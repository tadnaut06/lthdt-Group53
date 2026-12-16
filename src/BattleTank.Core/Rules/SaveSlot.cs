using System;
using BattleTank.Core.Interfaces;
using BattleTank.Core.Models;

namespace BattleTank.Core.Rules;

public sealed class SaveSlot
{
	private readonly IMatchStorage _storage;
	private readonly string _path;

	public SaveSlot(IMatchStorage storage, string path)
	{
		_storage = storage ?? throw new ArgumentNullException(nameof(storage));
		ArgumentException.ThrowIfNullOrWhiteSpace(path);
		_path = path;
	}

	public bool Exists => _storage.HasSave(_path);
	public SaveGameDTO Read(bool previous = false) => _storage.LoadGame(previous ? _path + ".bak" : _path);
	public void Write(SaveGameDTO state) => _storage.SaveGame(state, _path);
}