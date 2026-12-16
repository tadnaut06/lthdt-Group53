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
	private double _enemyShotDelay;

	public override void _PhysicsProcess(double delta)
	{
		if (State == GameState.WaveActive && !GetTree().Paused)
			_enemyShotDelay = Math.Max(0, _enemyShotDelay - delta);
	}

	public bool TryReserveEnemyShot()
	{
		if (State != GameState.WaveActive || _enemyShotDelay > 0 ||
			GetTree().GetNodeCountInGroup(EnemyTank.ShotGroup) >= 4) return false;
		_enemyShotDelay = 0.18;
		return true;
	}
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

	public GameState State { get; private set; } = GameState.Menu;
	private GameState _stateBeforePause = GameState.WaveActive;
	public int CurrentWave { get; private set; } = 0;
	public int EnemiesRemainingToSpawn { get; private set; }
	public int ActiveEnemyLimit => IsBossWave(CurrentWave) ? 4 : MaxActiveEnemies;
	public int ActiveEnemyCount => GetTree().GetNodeCountInGroup("enemies");

	private float _stateTimer = 3.0f;
	private float _waveInterval;
	private float _spawnTimer = 0f;
	private float _crateTimer = 10f;
	private readonly RandomNumberGenerator _rng = new();
	// Interleave distant regions so consecutive arrivals come from different areas.
	private SpawnPlanner _spawns;

	private EagleBase _base;
	private TileMapLayer _tileMap;
	private AudioManager _audio;

	// Core Logic & Data
	private SaveSlot _slot;
	private Leaderboard _leaderboard;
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

	public override void _ExitTree()
	{
		if (IsInstanceValid(_base)) _base.BaseDestroyed -= OnBaseDestroyed;
	}

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		AddToGroup("wave_manager");
		_rng.Randomize();
		_spawns = new SpawnPlanner(_rng);
		_viewportSize = GetViewport().GetVisibleRect().Size;

		LoadExternalConfigs();
		_ruleEngine = new RuleEngine(_balance);
		var storage = new JsonSaveStorage();
		_slot = new SaveSlot(storage, GameConfig.SaveSlotPath);
		_leaderboard = new Leaderboard(storage, GameConfig.HighScoresPath);

		_audio = new AudioManager();
		_audio.AddToGroup("audio_manager");
		AddChild(_audio);

		_base = GetTree().GetFirstNodeInGroup("base") as EagleBase;
		if (_base != null)
		{
			_base.Configure(_balance.BaseMaxHp);
			_base.BaseDestroyed += OnBaseDestroyed;
		}

		_tileMap = GetParent().GetNodeOrNull<TileMapLayer>("TileMapLayer");
		if (_tileMap != null) ArenaArt.Apply(_tileMap);

		BuildArena(1);
		SetupUI();

		if (GameConfig.PendingLoadSave != null)
		{
			var dto = GameConfig.PendingLoadSave;
			GameConfig.PendingLoadSave = null;
			// The parent cannot accept restored enemies while its children enter _Ready.
			Callable.From(() => RestoreFromSaveDto(dto)).CallDeferred();
		}
		else if (GameConfig.ModeSelected)
		{
			_ruleEngine.StartMatch();
			ApplyGameMode();
			StartIntermission(3.0f);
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

	private void BuildArena(int wave, bool preserveGuard = false)
	{
		if (_tileMap == null) return;

		MapDesigner.Build(_tileMap, wave, preserveGuard, _levels.Find(l => l.Wave == wave)?.ArenaIndex);
		_spawns.Rebuild(_tileMap);

		if (_bossHudBar != null)
		{
			_bossHudBar.Visible = false;
		}

		GD.Print($"Wave {wave} - Sân đấu: {_levels.Find(l => l.Wave == wave)?.ArenaName ?? MapDesigner.ArenaName(wave)} | {MapDesigner.BaseBrickCoords.Count} ô gạch bảo vệ.");
	}

	private void ShowModeMenu()
	{
		State = GameState.Menu;
		GetTree().Paused = true;
		if (_bannerPanel != null) _bannerPanel.Modulate = new Color(1, 1, 1, 0);
		if (_menuOverlay != null) _menuOverlay.Visible = true;
		ShowMenuPage(_mainMenuPage);
	}

	private void SelectMode(bool singlePlayer, TankRole p1Role, TankRole p2Role)
	{
		GameConfig.IsSinglePlayer = singlePlayer;
		GameConfig.Player1Role = p1Role;
		GameConfig.Player2Role = p2Role;
		GameConfig.ModeSelected = true;

		if (_menuOverlay != null) _menuOverlay.Visible = false;
		GetTree().Paused = false;
		_ruleEngine.StartMatch();
		ApplyGameMode();
		StartIntermission(3.0f);
	}

	private void ApplyGameMode()
	{
		var p1 = GetParent().GetNodeOrNull<PlayerTank>("playertank");
		var p2 = GetParent().GetNodeOrNull<PlayerTank>("playertank2");

		p1?.ConfigureRole(GameConfig.Player1Role, _balance);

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
			p2?.ConfigureRole(GameConfig.Player2Role, _balance);
			if (_p2HudBox != null) _p2HudBox.Visible = true;
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is not InputEventKey key || !key.Pressed || key.Echo) return;

		if (key.Keycode == Key.F11)
		{
			var window = GetWindow();
			window.Mode = window.Mode == Window.ModeEnum.Fullscreen ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
			GetViewport().SetInputAsHandled();
			return;
		}

		if (State == GameState.Menu)
		{
			if (key.Keycode == Key.Escape && HandleMenuBack())
				GetViewport().SetInputAsHandled();
			return;
		}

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
		_ruleEngine.Pause();
		_stateBeforePause = State;
		State = GameState.Paused;
		GetTree().Paused = true;
		if (_pauseNoticeLabel != null) _pauseNoticeLabel.Text = "";
		if (_muteBtn != null) _muteBtn.Text = (_audio != null && _audio.IsMuted) ? "ÂM THANH: ĐANG TẮT" : "ÂM THANH: ĐANG BẬT";
		if (_pauseOverlay != null) _pauseOverlay.Visible = true;
	}

	private void ResumeGame()
	{
		_ruleEngine.Resume();
		State = _stateBeforePause;
		GetTree().Paused = false;
		if (_pauseNoticeLabel != null) _pauseNoticeLabel.Text = "";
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
			ShowIntermissionBanner(Mathf.CeilToInt(Mathf.Max(0f, _stateTimer)), CurrentWave + 1,
				IsBossWave(CurrentWave + 1) ? BossWarning(CurrentWave + 1) : "");

			if (_stateTimer <= 0)
			{
				StartWave(CurrentWave + 1);
			}
		}
		else if (State == GameState.WaveActive)
		{
			_spawnTimer -= (float)delta;
			if (_spawnTimer <= 0 && EnemiesRemainingToSpawn > 0 && ActiveEnemyCount < ActiveEnemyLimit)
			{
				SpawnEnemy();
				_spawnTimer = _waveInterval;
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
		BuildArena(wave, preserveGuard: wave > 1);

		if (wave > 1)
		{
			RespawnDeadPlayers();
		}

		LevelConfig lvCfg = _levels.Find(l => l.Wave == wave);
		EnemiesRemainingToSpawn = _ruleEngine.ComputeEnemySpawnCount(wave, GameConfig.IsSinglePlayer, lvCfg);
		_waveInterval = RuleEngine.SpawnDelay(lvCfg, SpawnInterval);
		_spawnTimer = 0.5f;
		_crateTimer = _rng.RandfRange(7f, 11f);

		if (IsBossWave(wave))
		{
			_base?.Repair(3);
			_audio?.PlayAlert();
			bool final = wave == MaxWaves;
			ShowGameBanner(
				final ? "CẢNH BÁO FINAL BOSS" : "CẢNH BÁO MINI BOSS",
				ColCrimson,
				final ? $"WAVE {wave}: EAGLE REAPER" : $"WAVE {wave}: IRON CRAB",
				ColGold,
				final ? "PHÁO ĐÀI THÉP • HẠ GỤC TRÙM CUỐI ĐỂ KẾT THÚC CHIẾN DỊCH" : "ĐẤU TRƯỜNG MINI BOSS • BẮN SAU LƯNG ĐỂ GÂY ×3 SÁT THƯƠNG",
				final ? ColCrimson : ColGold,
				true);
			GD.Print($"WAVE {wave}: {BossWarning(wave)}");
			EmitSignal(SignalName.BossWaveStarted, wave, wave == MaxWaves);
			SpawnBoss(wave);
		}
		else
		{
			ShowGameBanner($"WAVE {wave}/{MaxWaves}", ColGold, $"WAVE {wave} BẮT ĐẦU!", ColTextMain,
				$"{_levels.Find(l => l.Wave == wave)?.ArenaName ?? MapDesigner.ArenaName(wave)} • TIÊU DIỆT TOÀN BỘ QUÂN ĐỊCH", ColGold, true);
		}

		MapDesigner.ResolveOverlaps(_tileMap);
		GD.Print($"Bắt đầu Wave {CurrentWave}: Tổng cộng {EnemiesRemainingToSpawn} kẻ địch.");
	}

	private void SpawnEnemy()
	{
		if (EnemyScene == null || !_spawns.TryPickSpawn(GetTree(), _base, out var spawnPos)) return;

		var enemy = EnemyScene.Instantiate<EnemyTank>();
		enemy.GlobalPosition = spawnPos;
		enemy.RestoreHealth(_balance.EnemyBaseHp, _balance.EnemyBaseHp);
		enemy.Speed = _ruleEngine.ComputeEnemySpeed(CurrentWave);
		enemy.EnemyDied += () => _ruleEngine.RecordEnemyKill();

		GetParent().AddChild(enemy);
		EnemiesRemainingToSpawn--;
	}

	/// <summary>Wave 5 gọi mini boss, wave 10 gọi final boss.</summary>
	private void SpawnBoss(int wave, SavedBossDTO saved = null)
	{
		PackedScene scene = wave == MaxWaves ? FinalBossScene : MiniBossScene;
		if (scene == null)
		{
			GD.Print($"Chưa gán scene boss cho wave {wave}!");
			return;
		}

		var boss = scene.Instantiate<BossTank>();
		boss.MaxHp = wave == MaxWaves ? _balance.FinalBossHp : _balance.MiniBossHp;
		boss.ConfigureSpeed(wave == MaxWaves ? _balance.FinalBossSpeed : _balance.MiniBossSpeed);
		if (GameConfig.IsSinglePlayer)
		{
			boss.MaxHp = Mathf.RoundToInt(boss.MaxHp * 0.7f);
		}
		Vector2 mapSize = MapDesigner.WorldSize;
		boss.GlobalPosition = wave == MaxWaves
			? new Vector2(mapSize.X * 0.5f, mapSize.Y * 0.22f)
			: new Vector2(mapSize.X * 0.5f, 72f);

		if (saved != null)
		{
			boss.GlobalPosition = new Vector2(saved.X, saved.Y);
			boss.RestoreHealth(saved.Hp, saved.MaxHp);
		}

		boss.BossHpChanged += OnBossHpChanged;
		boss.BossDefeated += OnBossDefeated;

		GetParent().AddChild(boss);
		if (saved != null && (saved.DirX != 0 || saved.DirY != 0)) boss.RestoreBehaviour(saved);
		GD.Print($"WAVE {wave}: {boss.BossName} xuất trận!");
	}

	private void OnBossHpChanged(string bossName, int currentHp, int maxHp)
	{
		UpdateBossHud(bossName, currentHp, maxHp);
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
		if (_ruleEngine.EvaluateVictory(EnemiesRemainingToSpawn, ActiveEnemyCount))
		{
			TriggerVictory();
			return;
		}

		_base?.Repair(1);
		RestoreBaseBricks(8);

		StartIntermission(intermission);
	}

	public void RepairBaseAndWalls(int baseHp, int brickCount)
	{
		_base?.Repair(baseHp);
		RestoreBaseBricks(brickCount);
	}

	private void SpawnSupplyCrate()
	{
		if (_tileMap == null) return;

		var occupied = new List<Vector2>();
		foreach (Node2D crate in GetTree().GetNodesInGroup("supply_crates"))
			occupied.Add(crate.GlobalPosition);
		foreach (Node2D item in GetTree().GetNodesInGroup("supply_pickups"))
			occupied.Add(item.GlobalPosition);

		for (int attempt = 0; attempt < 20; attempt++)
		{
			int cx = _rng.RandiRange(3, MapDesigner.Cols - 4);
			int cy = _rng.RandiRange(4, MapDesigner.Rows - 7);
			if (_tileMap.GetCellSourceId(new Vector2I(cx, cy)) != -1) continue;

			var center = _tileMap.ToGlobal(_tileMap.MapToLocal(new Vector2I(cx, cy)));
			if (occupied.Exists(p => p.DistanceTo(center) < 2 * MapDesigner.TileSize)) continue;
			var crate = new SupplyCrate { GlobalPosition = center };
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
		if (restored > 0) MapDesigner.ResolveOverlaps(_tileMap);
	}

	private void StartIntermission(float duration)
	{
		State = GameState.Intermission;
		_stateTimer = duration;
		ShowIntermissionBanner(Mathf.CeilToInt(duration), CurrentWave + 1,
			IsBossWave(CurrentWave + 1) ? BossWarning(CurrentWave + 1) : "");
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

		var alive = new List<bool>(players.Count);
		foreach (Node node in players)
			if (node is PlayerTank p) alive.Add(!p.IsDead && !p.IsDowned);

		if (_ruleEngine.EvaluateDefeat(false, alive))
		{
			TriggerGameOver(GameConfig.IsSinglePlayer
				? "NGƯỜI CHƠI ĐÃ TỬ TRẬN!"
				: "CẢ ĐỘI ĐÃ BỊ HẠ!");
		}
	}

	private void OnBaseDestroyed()
	{
		if (_ruleEngine.EvaluateDefeat(true, Array.Empty<bool>()))
			TriggerGameOver("ĐẠI BÀNG ĐÃ BỊ BẮN HẠ!");
	}

	private void TriggerGameOver(string reason)
	{
		if (State == GameState.GameOver || State == GameState.Victory) return;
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
				Player1Role = GameConfig.Player1Role,
				Player2Role = GameConfig.Player2Role,
				Version = 3,
				RandomState = _rng.State,
				EnemyShotDelay = _enemyShotDelay,
				CurrentWave = CurrentWave,
				IsIntermission = _stateBeforePause == GameState.Intermission,
				IntermissionRemaining = _stateTimer,
				SpawnRemaining = _spawnTimer,
				CrateRemaining = _crateTimer,
				SpawnIndex = _spawns.Cursor,
				EnemiesRemainingToSpawn = EnemiesRemainingToSpawn,
				BaseHp = _base?.CurrentHp ?? 10,
				Score = _score,
				TotalKills = _totalKills,
				BossesDefeated = _bossesDefeated,
				ElapsedSeconds = _matchElapsed
			};

			MatchSnapshot.Capture(dto, GetTree(), _tileMap);
			_slot.Write(dto);
			ShowMenuNotice("// ĐÃ LƯU TRẠNG THÁI → Data/saves/save_slot_1.json", ColGreen);
		}
		catch (Exception ex) when (ex is SaveCorruptedException or System.IO.IOException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException)
		{
			GD.PrintErr($"[Save] {ex.Message}");
			ShowMenuNotice("LỖI LƯU GAME!", ColCrimson);
		}
	}

	private void RestoreFromSaveDto(SaveGameDTO dto)
	{
		GameConfig.IsSinglePlayer = dto.IsSinglePlayer;
		GameConfig.Player1Role = dto.Player1Role;
		GameConfig.Player2Role = dto.Player2Role;
		GameConfig.ModeSelected = true;

		if (_menuOverlay != null) _menuOverlay.Visible = false;
		GetTree().Paused = false;

		ApplyGameMode();

		CurrentWave = dto.CurrentWave;
		EnemiesRemainingToSpawn = dto.EnemiesRemainingToSpawn;
		_matchElapsed = dto.ElapsedSeconds;
		_ruleEngine.RestoreSnapshot(dto.CurrentWave, dto.Score, dto.TotalKills, dto.BossesDefeated, dto.IsIntermission);

		BuildArena(Math.Max(1, CurrentWave));
		MatchSnapshot.Restore(dto, GetTree(), _tileMap, _base, EnemyScene, GetParent(), _ruleEngine, _balance.EnemyBaseHp);
		_spawns.Cursor = dto.SpawnIndex;
		_spawnTimer = dto.SpawnRemaining;
		_crateTimer = dto.CrateRemaining;
		if (dto.Version >= 3) _rng.State = dto.RandomState;
		_enemyShotDelay = dto.EnemyShotDelay;
		if (dto.IsIntermission)
		{
			MapDesigner.ResolveOverlaps(_tileMap);
			StartIntermission(dto.IntermissionRemaining);
			return;
		}

		_waveInterval = RuleEngine.SpawnDelay(_levels.Find(l => l.Wave == CurrentWave), SpawnInterval);
		if (IsBossWave(CurrentWave) && (dto.Boss != null ||
			(dto.Version == 1 && dto.BossesDefeated < (CurrentWave == MaxWaves ? 2 : 1))))
			SpawnBoss(CurrentWave, dto.Boss);

		MapDesigner.ResolveOverlaps(_tileMap);
		State = GameState.WaveActive;
		ShowGameBanner("TẢI TRẬN ĐẤU", ColCyan, $"WAVE {CurrentWave}/{MaxWaves}", ColTextMain,
			"ĐÃ KHÔI PHỤC TRẠNG THÁI TRẬN ĐẤU", ColCyan, true);
	}

	private void RecordHighScore(bool victory)
	{
		try
		{
			_leaderboard.Record(new HighScoreEntry
			{
				Mode = GameConfig.IsSinglePlayer ? "SINGLE" : "CO-OP",
				Score = _score,
				WaveReached = CurrentWave,
				Kills = _totalKills,
				Victory = victory
			});
		}
		catch (Exception ex) when (ex is SaveCorruptedException or System.IO.IOException or UnauthorizedAccessException)
		{
			GD.PrintErr($"[HighScore] {ex.Message}");
		}
	}
}
