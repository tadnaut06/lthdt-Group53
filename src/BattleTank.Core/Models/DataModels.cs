using System;
using System.Collections.Generic;

namespace BattleTank.Core.Models
{
	public class RoleStatsConfig
	{
		public int MaxHp { get; set; } = 3;
		public float Speed { get; set; } = 95f;
		public double ShootCooldown { get; set; } = 0.42;
		public int BulletDamage { get; set; } = 4;
		public float BulletSpeed { get; set; } = 480f;
		public float SkillDuration { get; set; } = 3.0f;
	}

	public class GameBalanceConfig
	{
		public RoleStatsConfig Sniper { get; set; } = new()
		{
			MaxHp = 3,
			Speed = 95f,
			ShootCooldown = 0.42,
			BulletDamage = 4,
			BulletSpeed = 480f,
			SkillDuration = 3.0f
		};

		public RoleStatsConfig Tanker { get; set; } = new()
		{
			MaxHp = 5,
			Speed = 78f,
			ShootCooldown = 0.55,
			BulletDamage = 1,
			BulletSpeed = 320f,
			SkillDuration = 5.0f
		};

		public int BaseMaxHp { get; set; } = 10;
		public int EnemyBaseHp { get; set; } = 4;
		public float EnemyBaseSpeed { get; set; } = 38f;
		public float EnemyWaveSpeedStep { get; set; } = 2.5f;
		public float EnemyWaveSpeedCap { get; set; } = 27f;
		public int MiniBossHp { get; set; } = 60;
		public float MiniBossSpeed { get; set; } = 42f;
		public int FinalBossHp { get; set; } = 160;
		public float FinalBossSpeed { get; set; } = 60f;
		public int KillEnemyScore { get; set; } = 100;
		public int KillBossScore { get; set; } = 1000;
		public int WaveClearScore { get; set; } = 250;

		public RoleStatsConfig GetRoleStats(CoreTankRole role) => role == CoreTankRole.Sniper ? Sniper : Tanker;
	}

	public class LevelConfig
	{
		public int Wave { get; set; }
		public string ArenaName { get; set; } = "";
		public int ArenaIndex { get; set; } = 1;
		public int CoopEnemyCount { get; set; }
		public int SingleEnemyCount { get; set; }
		public bool IsBossWave { get; set; }
		public bool IsFinalBoss { get; set; }
		public float SpawnInterval { get; set; } = 1.25f;
	}

	public class SavedPlayerDTO
	{
		public int PlayerId { get; set; }
		public CoreTankRole Role { get; set; }
		public int Hp { get; set; }
		public int Rage { get; set; }
		public float X { get; set; }
		public float Y { get; set; }
		public bool IsDead { get; set; }
	}

	public class SavedEnemyDTO
	{
		public float X { get; set; }
		public float Y { get; set; }
		public int Hp { get; set; }
		public float Speed { get; set; }
		public EnemyAIType AiType { get; set; }
	}

	public class SaveGameDTO
	{
		public int Version { get; set; } = 1;
		public bool IsSinglePlayer { get; set; }
		public CoreTankRole Player1Role { get; set; }
		public CoreTankRole Player2Role { get; set; }
		public int CurrentWave { get; set; }
		public int EnemiesRemainingToSpawn { get; set; }
		public int BaseHp { get; set; }
		public int Score { get; set; }
		public int TotalKills { get; set; }
		public int BossesDefeated { get; set; }
		public float ElapsedSeconds { get; set; }
		public List<SavedPlayerDTO> Players { get; set; } = new();
		public List<SavedEnemyDTO> ActiveEnemies { get; set; } = new();
		public List<int[]> DestroyedBaseBricks { get; set; } = new();
		public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
	}

	public class HighScoreEntry
	{
		public string Mode { get; set; } = "SINGLE";
		public int Score { get; set; }
		public int WaveReached { get; set; }
		public int Kills { get; set; }
		public bool Victory { get; set; }
		public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
	}
}
