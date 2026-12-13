using System;
using System.Collections.Generic;
using BattleTank.Core.Exceptions;
using BattleTank.Core.Infrastructure;
using BattleTank.Core.Models;
using BattleTank.Core.Rules;
using Godot;

public partial class WaveManager : Node
{
	[Export] public PackedScene EnemyScene;
	[Export] public float IntermissionDuration = 5f;
	[Export] public float BossIntermissionDuration = 10f;
	[Export] public float SpawnInterval = 1.25f;
	[Export] public int MaxActiveEnemies = 8;
	[Export] public PackedScene MiniBossScene;
	[Export] public PackedScene FinalBossScene;

	public const int MaxWaves = 10;
	public const int MiniBossWave = 5;

	[Signal] public delegate void BossWaveStartedEventHandler(int wave, bool isFinalBoss);

	public static bool IsBossWave(int wave) => wave == MiniBossWave || wave == MaxWaves;

	private static string BossWarning(int wave) => wave switch
	{
		MiniBossWave => "MINI BOSS XUẤT HIỆN!",
		MaxWaves => "FINAL BOSS XUẤT HIỆN!",
		_ => ""
	};

	public enum GameState
	{
		Menu,
		WaveActive,
		Intermission,
		Paused,
		Victory,
		GameOver
	}

	public GameState State { get; private set; } = GameState.Menu;
	private GameState _stateBeforePause = GameState.WaveActive;
	public int CurrentWave { get; private set; } = 0;
	public int EnemiesRemainingToSpawn { get; private set; }
	public int ActiveEnemyCount => GetTree().GetNodesInGroup("enemies").Count;

	private float _stateTimer = 3.0f;
	private float _spawnTimer = 0f;
	private float _crateTimer = 10f;
	private readonly RandomNumberGenerator _rng = new();
	private readonly List<Vector2> _spawnPoints = new();
	private int _spawnIndex = 0;

	private EagleBase _base;
	private TileMapLayer _tileMap;
	private AudioManager _audio;

	// Core Logic & Data
	private readonly JsonSaveStorage _saveStorage = new();
	private GameBalanceConfig _balance = new();
	private List<LevelConfig> _levels = new();
	private RuleEngine _ruleEngine;

	// UI & Match Stats
	private CanvasLayer _uiLayer;
	private Vector2 _viewportSize;
	private int _totalKills => _ruleEngine?.TotalKills ?? 0;
	private int _bossesDefeated => _ruleEngine?.BossesDefeated ?? 0;
	private int _score => _ruleEngine?.Score ?? 0;
	private float _matchElapsed = 0f;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		AddToGroup("wave_manager");
		_rng.Randomize();
		_viewportSize = GetViewport().GetVisibleRect().Size;

		LoadExternalConfigs();
		_ruleEngine = new RuleEngine(_balance);

		_audio = new AudioManager();
		_audio.AddToGroup("audio_manager");
		AddChild(_audio);

		_base = GetTree().GetFirstNodeInGroup("base") as EagleBase;
		if (_base != null)
		{
			_base.BaseDestroyed += OnBaseDestroyed;
		}

		_tileMap = GetParent().GetNodeOrNull<TileMapLayer>("TileMapLayer");

		SetupSpawnPoints();
		BuildArena(1);
		SetupUI();

		if (GameConfig.PendingLoadSave != null)
		{
			var dto = GameConfig.PendingLoadSave;
			GameConfig.PendingLoadSave = null;
			RestoreFromSaveDto(dto);
		}
		else if (GameConfig.ModeSelected)
		{
			_ruleEngine.StartMatch();
			ApplyGameMode();
			StartIntermission(3.0f, "CHUẨN BỊ WAVE 1!");
		}
		else
		{
			ShowModeMenu();
		}
	}

	private void LoadExternalConfigs()
	{
		try
		{
			_balance = JsonConfigLoader.LoadBalanceConfig(GameConfig.ConfigPath);
		}
		catch (InvalidLevelDataException ex)
		{
			GD.PrintErr($"[Config] {ex.Message} -> Dùng mặc định.");
			_balance = new GameBalanceConfig();
		}

		try
		{
			_levels = JsonConfigLoader.LoadLevels(GameConfig.LevelsPath);
		}
		catch (InvalidLevelDataException ex)
		{
			GD.PrintErr($"[Levels] {ex.Message} -> Dùng thông số mặc định.");
			_levels = new List<LevelConfig>();
		}
	}

	private void SetupSpawnPoints()
	{
		_spawnPoints.Clear();
		// Dùng kích thước bản đồ (512x512), không phải khung hình 800x800.
		float w = MapDesigner.WorldSize.X;
		float h = MapDesigner.WorldSize.Y;

		// 5 cửa xuất hiện quái trên đỉnh
		_spawnPoints.Add(new Vector2(w * 0.15f, 32));
		_spawnPoints.Add(new Vector2(w * 0.32f, 32));
		_spawnPoints.Add(new Vector2(w * 0.50f, 32));
		_spawnPoints.Add(new Vector2(w * 0.68f, 32));
		_spawnPoints.Add(new Vector2(w * 0.85f, 32));

		// 2 cửa đánh úp từ sườn
		_spawnPoints.Add(new Vector2(32, h * 0.40f));
		_spawnPoints.Add(new Vector2(w - 32, h * 0.40f));
	}

	/// <summary>Dựng lại toàn bộ địa hình theo sân đấu của wave.</summary>
	private void BuildArena(int wave)
	{
		if (_tileMap == null) return;

		MapDesigner.Build(_tileMap, wave);

		if (_bossHudBar != null)
		{
			_bossHudBar.Visible = false;
		}

		GD.Print($"Wave {wave} - Sân đấu: {MapDesigner.ArenaName(wave)} | {MapDesigner.BaseBrickCoords.Count} ô gạch bảo vệ.");
	}

	private void ShowModeMenu()
	{
		State = GameState.Menu;
		GetTree().Paused = true;
		if (_bannerPanel != null) _bannerPanel.Modulate = new Color(1, 1, 1, 0);
		if (_menuOverlay != null) _menuOverlay.Visible = true;
		ShowMenuPage(_mainMenuPage);
	}

	private void SelectMode(bool singlePlayer, PlayerTank.TankRole p1Role, PlayerTank.TankRole p2Role)
	{
		GameConfig.IsSinglePlayer = singlePlayer;
		GameConfig.Player1Role = p1Role;
		GameConfig.Player2Role = p2Role;
		GameConfig.ModeSelected = true;

		if (_menuOverlay != null) _menuOverlay.Visible = false;
		GetTree().Paused = false;
		_ruleEngine.StartMatch();
		ApplyGameMode();
		StartIntermission(3.0f, "CHUẨN BỊ WAVE 1!");
	}

	private void ApplyGameMode()
	{
		var p1 = GetParent().GetNodeOrNull<PlayerTank>("playertank");
		var p2 = GetParent().GetNodeOrNull<PlayerTank>("playertank2");

		p1?.SetRole(GameConfig.Player1Role);

		if (GameConfig.IsSinglePlayer)
		{
			if (p2 != null)
			{
				p2.RemoveFromGroup("players");
				p2.QueueFree();
			}
			if (_p2HudBox != null) _p2HudBox.Visible = false;
		}
		else
		{
			p2?.SetRole(GameConfig.Player2Role);
			if (_p2HudBox != null) _p2HudBox.Visible = true;
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is not InputEventKey key || !key.Pressed || key.Echo) return;
		if (key.Keycode != Key.Escape && key.Keycode != Key.P) return;

		if (State == GameState.WaveActive || State == GameState.Intermission)
		{
			PauseGame();
			GetViewport().SetInputAsHandled();
		}
		else if (State == GameState.Paused)
		{
			ResumeGame();
			GetViewport().SetInputAsHandled();
		}
	}

	private void PauseGame()
	{
		_stateBeforePause = State;
		State = GameState.Paused;
		GetTree().Paused = true;
		if (_pauseOverlay != null) _pauseOverlay.Visible = true;
	}

	private void ResumeGame()
	{
		State = _stateBeforePause;
		GetTree().Paused = false;
		if (_pauseOverlay != null) _pauseOverlay.Visible = false;
	}

	public override void _Process(double delta)
	{
		UpdateUI();

		if (State == GameState.Menu || State == GameState.Paused) return;

		if (State == GameState.GameOver || State == GameState.Victory)
		{
			if (Input.IsKeyPressed(Key.M))
			{
				GameConfig.ModeSelected = false;
				GetTree().ReloadCurrentScene();
				return;
			}
			if (Input.IsActionJustPressed("ui_accept") || Input.IsActionJustPressed("p1_shoot") || Input.IsActionJustPressed("p2_shoot"))
			{
				GetTree().ReloadCurrentScene();
			}
			return;
		}

		_matchElapsed += (float)delta;
		CheckPlayerStatus();

		if (State == GameState.Intermission)
		{
			_stateTimer -= (float)delta;
			string nextWarning = IsBossWave(CurrentWave + 1) ? $"\n{BossWarning(CurrentWave + 1)}" : "";
			ShowBannerText($"NGHỈ NGƠI: {Mathf.CeilToInt(_stateTimer)}s  |  SẮP RA WAVE {CurrentWave + 1}{nextWarning}", ColTextMain, false);

			if (_stateTimer <= 0)
			{
				StartWave(CurrentWave + 1);
			}
		}
		else if (State == GameState.WaveActive)
		{
			_spawnTimer -= (float)delta;
			int maxActive = IsBossWave(CurrentWave) ? 4 : MaxActiveEnemies;
			if (_spawnTimer <= 0 && EnemiesRemainingToSpawn > 0 && ActiveEnemyCount < maxActive)
			{
				SpawnEnemy();
				_spawnTimer = SpawnInterval;
			}

			if (EnemiesRemainingToSpawn <= 0 && ActiveEnemyCount <= 0)
			{
				OnWaveCleared();
			}

			_crateTimer -= (float)delta;
			if (_crateTimer <= 0f)
			{
				SpawnSupplyCrate();
				_crateTimer = _rng.RandfRange(11f, 15f);
			}
		}
	}

	private void StartWave(int wave)
	{
		CurrentWave = wave;
		State = GameState.WaveActive;
		_ruleEngine.BeginWave(wave);
		BuildArena(wave);

		if (wave > 1)
		{
			RespawnDeadPlayers();
		}

		LevelConfig lvCfg = _levels.Find(l => l.Wave == wave);
		EnemiesRemainingToSpawn = _ruleEngine.ComputeEnemySpawnCount(wave, GameConfig.IsSinglePlayer, lvCfg);
		_spawnTimer = 0.5f;
		_crateTimer = _rng.RandfRange(7f, 11f);

		if (IsBossWave(wave))
		{
			_base?.Repair(3);
			_audio?.PlayAlert();
			ShowBannerText($"◆ WAVE {CurrentWave}/{MaxWaves}: {BossWarning(wave)} ◆", ColCrimson, true);
			GD.Print($"WAVE {wave}: {BossWarning(wave)}");
			EmitSignal(SignalName.BossWaveStarted, wave, wave == MaxWaves);
			SpawnBoss(wave);
		}
		else
		{
			ShowBannerText($"◆ WAVE {CurrentWave}/{MaxWaves} BẮT ĐẦU! ◆", ColGoldBright, true);
		}

		GD.Print($"Bắt đầu Wave {CurrentWave}: Tổng cộng {EnemiesRemainingToSpawn} kẻ địch.");
	}

	private void SpawnEnemy()
	{
		if (EnemyScene == null || _spawnPoints.Count == 0) return;

		Vector2 spawnPos = _spawnPoints[_spawnIndex];
		_spawnIndex = (_spawnIndex + 1) % _spawnPoints.Count;

		var enemy = EnemyScene.Instantiate<EnemyTank>();
		enemy.GlobalPosition = spawnPos;
		enemy.Hp = _balance.EnemyBaseHp;
		enemy.Speed = _ruleEngine.ComputeEnemySpeed(CurrentWave);
		enemy.EnemyDied += () => _ruleEngine.RecordEnemyKill();

		GetParent().AddChild(enemy);
		EnemiesRemainingToSpawn--;
	}

	/// <summary>Wave 5 gọi mini boss, wave 10 gọi final boss.</summary>
	private void SpawnBoss(int wave)
	{
		PackedScene scene = wave == MaxWaves ? FinalBossScene : MiniBossScene;
		if (scene == null)
		{
			GD.Print($"Chưa gán scene boss cho wave {wave}!");
			return;
		}

		var boss = scene.Instantiate<BossTank>();
		if (GameConfig.IsSinglePlayer)
		{
			boss.MaxHp = Mathf.RoundToInt(boss.MaxHp * 0.7f);
		}
		Vector2 mapSize = MapDesigner.WorldSize;
		boss.GlobalPosition = wave == MaxWaves
			? new Vector2(mapSize.X * 0.5f, mapSize.Y * 0.22f)
			: new Vector2(mapSize.X * 0.5f, 72f);

		boss.BossHpChanged += OnBossHpChanged;
		boss.BossDefeated += OnBossDefeated;

		GetParent().AddChild(boss);
		GD.Print($"WAVE {wave}: {boss.BossName} xuất trận!");
	}

	private void OnBossHpChanged(string bossName, int currentHp, int maxHp)
	{
		if (_bossHudBar == null) return;

		_bossHudBar.Visible = currentHp > 0;
		_bossNameLabel.Text = bossName;
		_bossHpBar.MaxValue = maxHp;
		_bossHpBar.Value = currentHp;
		_bossHpValueLabel.Text = $"{currentHp}/{maxHp}";
	}

	private void OnBossDefeated(string bossName)
	{
		_ruleEngine.RecordBossDefeated();
		if (_bossHudBar != null)
		{
			_bossHudBar.Visible = false;
		}

		GD.Print($"{bossName} đã bị hạ{(CurrentWave == MaxWaves ? " - trùm cuối!" : "")}.");
	}

	private void OnWaveCleared()
	{
		GD.Print($"HOÀN THÀNH WAVE {CurrentWave}!");
		_ruleEngine.RecordWaveCleared();

		var intermission = IsBossWave(CurrentWave) ? BossIntermissionDuration : IntermissionDuration;
		if (CurrentWave >= MaxWaves)
		{
			TriggerVictory();
			return;
		}

		_base?.Repair(1);
		RestoreBaseBricks(8);

		StartIntermission(intermission, $"WAVE {CurrentWave} THÀNH CÔNG!\nĐÃ HỒI PHỤC CĂN CỨ {Mathf.CeilToInt(_base?.CurrentHp ?? 0)}/{_base?.MaxHp ?? 0} HP");
	}

	public void RepairBaseAndWalls(int baseHp, int brickCount)
	{
		_base?.Repair(baseHp);
		RestoreBaseBricks(brickCount);
	}

	private void SpawnSupplyCrate()
	{
		if (_tileMap == null) return;

		for (int attempt = 0; attempt < 20; attempt++)
		{
			int cx = _rng.RandiRange(3, MapDesigner.Cols - 4);
			int cy = _rng.RandiRange(4, MapDesigner.Rows - 7);
			if (_tileMap.GetCellSourceId(new Vector2I(cx, cy)) != -1) continue;

			var crate = new SupplyCrate
			{
				GlobalPosition = new Vector2((cx + 0.5f) * MapDesigner.TileSize, (cy + 0.5f) * MapDesigner.TileSize)
			};
			GetParent().AddChild(crate);
			return;
		}
	}

	private void RestoreBaseBricks(int count)
	{
		if (_tileMap == null) return;

		int restored = 0;
				foreach (Vector2I cell in MapDesigner.BaseBrickCoords)
		{
			if (_tileMap.GetCellSourceId(cell) == -1)
			{
				_tileMap.SetCell(cell, 0, new Vector2I(0, 0));
				restored++;
				if (restored >= count) break;
			}
		}
	}

	private void StartIntermission(float duration, string message)
	{
		State = GameState.Intermission;
		_stateTimer = duration;
		ShowBannerText(message, ColTextMain, false);
	}

	private void RespawnDeadPlayers()
	{
		foreach (Node node in GetTree().GetNodesInGroup("players"))
		{
			if (node is PlayerTank p && (p.IsDead || p.IsDowned))
			{
				p.RespawnForNewWave();
			}
		}
	}

	private void CheckPlayerStatus()
	{
		var players = GetTree().GetNodesInGroup("players");
		if (players.Count == 0) return;

		bool anyAlive = false;
		foreach (Node node in players)
		{
			if (node is PlayerTank p && !p.IsDead)
			{
				anyAlive = true;
				break;
			}
		}

		if (!anyAlive)
		{
			TriggerGameOver(GameConfig.IsSinglePlayer
				? "NGƯỜI CHƠI ĐÃ TỬ TRẬN!"
				: "CẢ 2 NGƯỜI CHƠI ĐÃ TỬ TRẬN!");
		}
	}

	private void OnBaseDestroyed()
	{
		TriggerGameOver("ĐẠI BÀNG ĐÃ BỊ BẮN HẠ!");
	}

	private void TriggerGameOver(string reason)
	{
		State = GameState.GameOver;
		RecordHighScore(victory: false);
		ShowEndScreen(false, reason);
		GD.Print($"GAME OVER: {reason}");
	}

	private void TriggerVictory()
	{
		State = GameState.Victory;
		RecordHighScore(victory: true);
		ShowEndScreen(true, $"BẠN ĐÃ VƯỢT QUA {MaxWaves} WAVE VÀ HẠ GỤC FINAL BOSS!");
		GD.Print("CHIẾN THẮNG: Đã vượt qua toàn bộ 10 wave!");
	}

	private void SaveCurrentMatch()
	{
		try
		{
			var dto = new SaveGameDTO
			{
				IsSinglePlayer = GameConfig.IsSinglePlayer,
				Player1Role = (CoreTankRole)GameConfig.Player1Role,
				Player2Role = (CoreTankRole)GameConfig.Player2Role,
				CurrentWave = Math.Max(1, CurrentWave),
				EnemiesRemainingToSpawn = EnemiesRemainingToSpawn,
				BaseHp = _base?.CurrentHp ?? 10,
				Score = _score,
				TotalKills = _totalKills,
				BossesDefeated = _bossesDefeated,
				ElapsedSeconds = _matchElapsed
			};

			foreach (Node node in GetTree().GetNodesInGroup("players"))
			{
				if (node is not PlayerTank p) continue;
				dto.Players.Add(new SavedPlayerDTO
				{
					PlayerId = p.PlayerId,
					Role = (CoreTankRole)p.Role,
					Hp = p.CurrentHp,
					Rage = p.CurrentRage,
					X = p.GlobalPosition.X,
					Y = p.GlobalPosition.Y,
					IsDead = p.IsDead
				});
			}

			foreach (Node node in GetTree().GetNodesInGroup("enemies"))
			{
				if (node is EnemyTank e)
				{
					dto.ActiveEnemies.Add(new SavedEnemyDTO
					{
						X = e.GlobalPosition.X,
						Y = e.GlobalPosition.Y,
						Hp = e.Hp,
						Speed = e.Speed,
						AiType = e.AiType
					});
				}
			}

			if (_tileMap != null)
			{
				foreach (Vector2I cell in MapDesigner.BaseBrickCoords)
				{
					if (_tileMap.GetCellSourceId(cell) == -1)
						dto.DestroyedBaseBricks.Add(new[] { cell.X, cell.Y });
				}
			}

			_saveStorage.SaveGame(dto, GameConfig.SaveSlotPath);
			ShowMenuNotice("ĐÃ LƯU TRẠNG THÁI TRẬN ĐẤU!", ColGreen);
		}
		catch (Exception ex)
		{
			GD.PrintErr($"[Save] {ex.Message}");
			ShowMenuNotice("LỖI LƯU GAME!", ColCrimson);
		}
	}

	private void RestoreFromSaveDto(SaveGameDTO dto)
	{
		GameConfig.IsSinglePlayer = dto.IsSinglePlayer;
		GameConfig.Player1Role = (PlayerTank.TankRole)dto.Player1Role;
		GameConfig.Player2Role = (PlayerTank.TankRole)dto.Player2Role;
		GameConfig.ModeSelected = true;

		if (_menuOverlay != null) _menuOverlay.Visible = false;
		GetTree().Paused = false;

		ApplyGameMode();

		CurrentWave = dto.CurrentWave;
		EnemiesRemainingToSpawn = dto.EnemiesRemainingToSpawn;
		_matchElapsed = dto.ElapsedSeconds;
		_ruleEngine.RestoreSnapshot(dto.CurrentWave, dto.Score, dto.TotalKills, dto.BossesDefeated);

		BuildArena(CurrentWave);
		if (_tileMap != null && dto.DestroyedBaseBricks != null)
		{
			foreach (int[] c in dto.DestroyedBaseBricks)
			{
				if (c.Length >= 2) _tileMap.EraseCell(new Vector2I(c[0], c[1]));
			}
		}

		if (_base != null)
		{
			int diff = _base.CurrentHp - dto.BaseHp;
			if (diff > 0) _base.TakeDamage(diff);
			else if (diff < 0) _base.Repair(-diff);
		}

		foreach (Node node in GetTree().GetNodesInGroup("players"))
		{
			if (node is not PlayerTank p) continue;
			var saved = dto.Players.Find(sp => sp.PlayerId == p.PlayerId);
			if (saved != null)
				p.RestoreFromSave(saved.Hp, saved.Rage, saved.IsDead, new Vector2(saved.X, saved.Y));
		}

		if (EnemyScene != null && dto.ActiveEnemies != null)
		{
			foreach (var se in dto.ActiveEnemies)
			{
				var enemy = EnemyScene.Instantiate<EnemyTank>();
				enemy.GlobalPosition = new Vector2(se.X, se.Y);
				enemy.Hp = Math.Max(1, se.Hp);
				enemy.Speed = se.Speed;
				enemy.SetAiType(se.AiType);
				enemy.EnemyDied += () => _ruleEngine.RecordEnemyKill();
				GetParent().AddChild(enemy);
			}
		}

		State = GameState.WaveActive;
		ShowBannerText($"◆ ĐÃ TẢI SAVE — WAVE {CurrentWave}/{MaxWaves} ◆", ColCyan, true);
	}

	private void RecordHighScore(bool victory)
	{
		try
		{
			var list = _saveStorage.LoadHighScores(GameConfig.HighScoresPath);
			list.Add(new HighScoreEntry
			{
				Mode = GameConfig.IsSinglePlayer ? "SINGLE" : "CO-OP",
				Score = _score,
				WaveReached = CurrentWave,
				Kills = _totalKills,
				Victory = victory
			});
			_saveStorage.SaveHighScores(list, GameConfig.HighScoresPath);
		}
		catch (SaveCorruptedException ex)
		{
			GD.PrintErr($"[HighScore] {ex.Message}");
		}
	}
}
