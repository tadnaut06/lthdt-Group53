using BattleTank.Core.Models;

namespace BattleTank.Core.Interfaces
{
	public interface IDamageable
	{
		int CurrentHp { get; }
		int MaxHp { get; }
		bool IsAlive { get; }
		void TakeDamage(int damage);
	}

	public interface IInputProvider
	{
		Vec2 GetMoveInput(int playerId);
		bool IsShootPressed(int playerId);
		bool IsSkillJustPressed(int playerId);
	}

	public interface IAIStrategy
	{
		string Name { get; }
		Vec2 ChooseDirection(Vec2 selfPos, Vec2 currentDir, Vec2? nearestPlayerPos, Vec2 basePos, bool[] clearDirs, float jitter);
	}

	public interface ISaveStorage : IMatchStorage, IScoreStorage { }

	public interface IMatchStorage
	{
		void SaveGame(SaveGameDTO dto, string slotPath);
		SaveGameDTO LoadGame(string slotPath);
		bool HasSave(string slotPath);
	}

	public interface IScoreStorage
	{
		System.Collections.Generic.List<HighScoreEntry> LoadHighScores(string path);
		void SaveHighScores(System.Collections.Generic.List<HighScoreEntry> entries, string path);
	}
}
