using System;
using System.Collections.Generic;
using BattleTank.Core.Exceptions;
using BattleTank.Core.Models;

namespace BattleTank.Core.Rules
{
	public sealed class RuleEngine
	{
		public const int MaxWaves = 10;
		public const int MiniBossWave = 5;

		public CoreGameState State { get; private set; } = CoreGameState.Menu;
		public int CurrentWave { get; private set; }
		public int Score { get; private set; }
		public int TotalKills { get; private set; }
		public int BossesDefeated { get; private set; }

		private CoreGameState _stateBeforePause = CoreGameState.WaveActive;
		private readonly GameBalanceConfig _balance;

		public event Action<CoreGameState> StateChanged;
		public event Action<int> ScoreChanged;

		public RuleEngine(GameBalanceConfig balance = null)
		{
			_balance = balance ?? new GameBalanceConfig();
		}

		public void StartMatch()
		{
			CurrentWave = 0;
			Score = 0;
			TotalKills = 0;
			BossesDefeated = 0;
			TransitionTo(CoreGameState.Intermission);
		}

		public void BeginWave(int wave)
		{
			if (wave < 1 || wave > MaxWaves)
				throw new InvalidLevelDataException($"Wave {wave} ngoài phạm vi hợp lệ 1..{MaxWaves}.");

			CurrentWave = wave;
			TransitionTo(CoreGameState.WaveActive);
		}

		public void Pause()
		{
			if (State != CoreGameState.WaveActive && State != CoreGameState.Intermission)
				throw new InvalidGameStateException($"Không thể Pause từ trạng thái {State}.");

			_stateBeforePause = State;
			TransitionTo(CoreGameState.Paused);
		}

		public void Resume()
		{
			if (State != CoreGameState.Paused)
				throw new InvalidGameStateException($"Không thể Resume khi trạng thái là {State}.");

			TransitionTo(_stateBeforePause);
		}

		public void RecordEnemyKill()
		{
			TotalKills++;
			AddScore(_balance.KillEnemyScore);
		}

		public void RecordBossDefeated()
		{
			BossesDefeated++;
			AddScore(_balance.KillBossScore);
		}

		public void RecordWaveCleared()
		{
			AddScore(_balance.WaveClearScore);
			if (CurrentWave < MaxWaves) TransitionTo(CoreGameState.Intermission);
		}

		public void AddScore(int delta)
		{
			if (delta <= 0) return;
			Score += delta;
			ScoreChanged?.Invoke(Score);
		}

		public bool EvaluateDefeat(bool baseDestroyed, IReadOnlyList<bool> playerAliveFlags)
		{
			// Late callbacks must not replace a result already shown to the players.
			if (State is CoreGameState.GameOver or CoreGameState.Victory) return false;
			if (baseDestroyed)
			{
				TransitionTo(CoreGameState.GameOver);
				return true;
			}

			bool anyAlive = false;
			if (playerAliveFlags != null)
			{
				for (int i = 0; i < playerAliveFlags.Count; i++)
				{
					if (playerAliveFlags[i])
					{
						anyAlive = true;
						break;
					}
				}
			}

			if (!anyAlive)
			{
				TransitionTo(CoreGameState.GameOver);
				return true;
			}

			return false;
		}

		public bool EvaluateVictory(int enemiesRemainingToSpawn, int activeEnemies)
		{
			if (State is CoreGameState.GameOver or CoreGameState.Victory) return false;
			if (CurrentWave >= MaxWaves && enemiesRemainingToSpawn <= 0 && activeEnemies <= 0)
			{
				TransitionTo(CoreGameState.Victory);
				return true;
			}
			return false;
		}

		public int ComputeEnemySpawnCount(int wave, bool isSinglePlayer, LevelConfig level = null)
		{
			if (level != null)
				return isSinglePlayer ? level.SingleEnemyCount : level.CoopEnemyCount;

			bool isBoss = wave == MiniBossWave || wave == MaxWaves;
			if (isSinglePlayer)
				return isBoss ? (wave == MaxWaves ? 3 : 2) : Math.Max(4, (6 + wave * 2) * 2 / 3);
			return isBoss ? (wave == MaxWaves ? 5 : 4) : 6 + wave * 2;
		}

		public float ComputeEnemySpeed(int wave)
		{
			return _balance.EnemyBaseSpeed + Math.Min(_balance.EnemyWaveSpeedCap, wave * _balance.EnemyWaveSpeedStep);
		}

		public static float SpawnDelay(LevelConfig level, float fallback) =>
			level?.SpawnInterval > 0 && float.IsFinite(level.SpawnInterval) ? level.SpawnInterval : fallback;

		public void RestoreSnapshot(int wave, int score, int kills, int bosses, bool intermission = false)
		{
			CurrentWave = Math.Clamp(wave, intermission ? 0 : 1, MaxWaves);
			Score = Math.Max(0, score);
			TotalKills = Math.Max(0, kills);
			BossesDefeated = Math.Max(0, bosses);
			TransitionTo(intermission ? CoreGameState.Intermission : CoreGameState.WaveActive);
		}

		private void TransitionTo(CoreGameState next)
		{
			State = next;
			StateChanged?.Invoke(next);
		}
	}
}
