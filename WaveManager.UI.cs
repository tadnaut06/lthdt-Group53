using System;
using BattleTank.Core.Exceptions;
using Godot;

public partial class WaveManager
{
	// ── Military Tactical Amber palette (matches menu.png) ──────────────────
	private static readonly Color ColBaseCanvas    = new("#0D1117"); // near-black navy background
	private static readonly Color ColPanelBase     = new("#161B22"); // panel dark
	private static readonly Color ColSurfaceElevated = new("#1C2333"); // elevated surface
	private static readonly Color ColTrenchBorder  = new("#30363D"); // border / divider
	private static readonly Color ColGold          = new("#F5A623"); // amber gold — primary accent
	private static readonly Color ColGoldBright    = new("#FFD60A"); // bright amber — hover / title
	private static readonly Color ColCyan          = new("#30D5C8"); // teal cyan — secondary / status
	private static readonly Color ColAmber         = new("#FF8C00"); // orange amber — Tanker accent
	private static readonly Color ColCrimson       = new("#FF4D4F"); // red — danger / boss
	private static readonly Color ColTextMain      = new("#E6EDF3"); // near-white text
	private static readonly Color ColTextMuted     = new("#8B949E"); // muted text
	private static readonly Color ColOutline       = new("#010409"); // outline / shadow
	private static readonly Color ColGreen         = new("#3FB950"); // success / base HP

	private enum MenuBtnStyle
	{
		GoldPrimary,
		Steel,
		Cyan,
		Amber,
		Crimson
	}

	// HUD elements
	private PanelContainer _topHudBar;
	private Label _waveLabel;
	private Label _scoreLabel;
	private ProgressBar _baseHpBar;
	private Label _baseHpLabel;
	private Label _enemiesLeftLabel;

	private PanelContainer _bossHudBar;
	private Label _bossNameLabel;
	private ProgressBar _bossHpBar;
	private Label _bossHpValueLabel;

	private PanelContainer _p1HudBox;
	private Label _p1TopLabel;
	private ProgressBar _p1RageBar;
	private Label _p1SubLabel;
	private PanelContainer _p2HudBox;
	private Label _p2TopLabel;
	private ProgressBar _p2RageBar;
	private Label _p2SubLabel;

	private PanelContainer _bannerPanel;
	private Label _bannerLabel;

	// Menu & End screen overlays
	private ColorRect _menuOverlay;
	private ColorRect _pauseOverlay;
	private VBoxContainer _mainMenuPage;
	private VBoxContainer _howToPlayPage;
	private VBoxContainer _highScoresPage;
	private Label _highScoresBody;
	private Label _menuNoticeLabel;
	private Label _pauseNoticeLabel;
	private Button _muteBtn;
	private VBoxContainer _modeSelectPage;
	private VBoxContainer _singleRolePage;
	private VBoxContainer _coopRolePage;

	private ColorRect _endOverlay;
	private PanelContainer _endCard;
	private Label _endTagLabel;
	private Label _endTitleLabel;
	private Label _endSubLabel;
	private Label _endStatsLabel;
	private Label _endTipLabel;
	private Button _endRetryBtn;
	private Button _endModeBtn;

	private void SetupUI()
	{
		_uiLayer = new CanvasLayer { ProcessMode = ProcessModeEnum.Always };
		AddChild(_uiLayer);

		var boxyFont = new SystemFont
		{
			FontNames = new[] { "Consolas", "Lucida Console", "Courier New", "monospace" },
			FontWeight = 700,
			SubpixelPositioning = TextServer.SubpixelPositioning.Disabled
		};

		var rootControl = new Control
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect,
			Theme = new Theme { DefaultFont = boxyFont }
		};
		_uiLayer.AddChild(rootControl);

		SetupInGameHud(rootControl);
		SetupBanner(rootControl);
		SetupModeMenu(rootControl);
		SetupPauseMenu(rootControl);
		SetupEndScreen(rootControl);
	}

	private void SetupInGameHud(Control root)
	{
		Color hudBg = new(ColBaseCanvas.R, ColBaseCanvas.G, ColBaseCanvas.B, 0.82f);

		// Top-Left compact pill: Wave | Quái | Điểm | Đại Bàng HQ
		_topHudBar = new PanelContainer
		{
			Position = new Vector2(8, 6),
			Size = new Vector2(465, 26)
		};
		_topHudBar.AddThemeStyleboxOverride("panel", CreateSharpStyle(hudBg, ColTrenchBorder, 1));
		root.AddChild(_topHudBar);

		var topMargin = CreateMargin(8, 8, 3, 3);
		_topHudBar.AddChild(topMargin);

		var topRow = new HBoxContainer();
		topRow.AddThemeConstantOverride("separation", 10);
		topMargin.AddChild(topRow);

		_waveLabel = MakeLabel("W1/10", 11, ColGoldBright);
		topRow.AddChild(_waveLabel);

		_enemiesLeftLabel = MakeLabel("QUÁI:00", 11, ColCyan);
		topRow.AddChild(_enemiesLeftLabel);

		_scoreLabel = MakeLabel("ĐIỂM:0", 11, ColAmber);
		topRow.AddChild(_scoreLabel);

		var baseBox = new HBoxContainer();
		baseBox.AddThemeConstantOverride("separation", 5);
		topRow.AddChild(baseBox);

		baseBox.AddChild(MakeLabel("HQ", 11, ColTextMuted));
		_baseHpBar = CreateBar(70, 8, ColGreen);
		baseBox.AddChild(_baseHpBar);
		_baseHpLabel = MakeLabel("10/10", 11, ColGreen);
		baseBox.AddChild(_baseHpLabel);

		// Top-Right compact Boss pill (only visible on Boss waves)
		_bossHudBar = new PanelContainer
		{
			Position = new Vector2(_viewportSize.X - 310, 6),
			Size = new Vector2(302, 26),
			Visible = false
		};
		_bossHudBar.AddThemeStyleboxOverride("panel", CreateSharpStyle(hudBg, ColCrimson, 1));
		root.AddChild(_bossHudBar);

		var bossMargin = CreateMargin(8, 8, 3, 3);
		_bossHudBar.AddChild(bossMargin);

		var bossRow = new HBoxContainer();
		bossRow.AddThemeConstantOverride("separation", 8);
		bossMargin.AddChild(bossRow);

		_bossNameLabel = MakeLabel("IRON CRAB", 11, ColCrimson);
		bossRow.AddChild(_bossNameLabel);

		_bossHpBar = CreateBar(110, 8, ColCrimson);
		_bossHpBar.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		bossRow.AddChild(_bossHpBar);

		_bossHpValueLabel = MakeLabel("60/60", 11, ColTextMain);
		bossRow.AddChild(_bossHpValueLabel);

		// Bottom-Left P1 corner pill & Bottom-Right P2 corner pill (leaving center base completely clear!)
		(_p1HudBox, _p1TopLabel, _p1RageBar, _p1SubLabel) = CreatePlayerHudCorner(root, hudBg, new Vector2(8, _viewportSize.Y - 34), ColCyan);
		(_p2HudBox, _p2TopLabel, _p2RageBar, _p2SubLabel) = CreatePlayerHudCorner(root, hudBg, new Vector2(_viewportSize.X - 278, _viewportSize.Y - 34), ColAmber);
	}

	private (PanelContainer, Label, ProgressBar, Label) CreatePlayerHudCorner(Control root, Color hudBg, Vector2 pos, Color accent)
	{
		var panel = new PanelContainer
		{
			Position = pos,
			Size = new Vector2(270, 28)
		};
		panel.AddThemeStyleboxOverride("panel", CreateSharpStyle(hudBg, ColTrenchBorder, 1));
		root.AddChild(panel);

		var margin = CreateMargin(8, 8, 4, 4);
		panel.AddChild(margin);

		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 8);
		margin.AddChild(row);

		var top = MakeLabel("P1 [SNIPER]", 11, accent);
		row.AddChild(top);

		var bar = CreateBar(56, 7, accent);
		row.AddChild(bar);

		var sub = MakeLabel("3/3 | 0%", 11, ColTextMain);
		sub.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		sub.HorizontalAlignment = HorizontalAlignment.Right;
		row.AddChild(sub);

		return (panel, top, bar, sub);
	}

	private void SetupBanner(Control root)
	{
		_bannerPanel = new PanelContainer
		{
			Position = new Vector2(_viewportSize.X / 2f - 280, _viewportSize.Y / 2f - 44),
			Size = new Vector2(560, 76),
			Modulate = new Color(1, 1, 1, 0)
		};
		_bannerPanel.AddThemeStyleboxOverride("panel", CreateSharpStyle(
			new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.92f), ColGold, 2));
		root.AddChild(_bannerPanel);
		AddLBrackets(_bannerPanel, ColGoldBright, 10, 2);

		_bannerLabel = new Label
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		_bannerLabel.AddThemeFontSizeOverride("font_size", 16);
		_bannerLabel.AddThemeColorOverride("font_color", ColGoldBright);
		_bannerLabel.AddThemeColorOverride("font_outline_color", ColOutline);
		_bannerLabel.AddThemeConstantOverride("outline_size", 3);
		_bannerPanel.AddChild(_bannerLabel);
	}

	private void ShowBannerText(string text, Color color, bool fadeAfter)
	{
		if (_bannerPanel == null || _bannerLabel == null) return;

		_bannerLabel.Text = text;
		_bannerLabel.AddThemeColorOverride("font_color", color);
		_bannerPanel.Modulate = Colors.White;

		if (fadeAfter)
		{
			var tween = CreateTween();
			tween.TweenProperty(_bannerPanel, "modulate:a", 1.0f, 0.1f);
			tween.TweenInterval(1.6f);
			tween.TweenProperty(_bannerPanel, "modulate:a", 0.0f, 0.45f);
		}
	}

	// Sidebar nav items used for highlight syncing
	private Button _sidebarPlayBtn;
	private Button _sidebarTelBtn;
	private Button _sidebarHangarBtn;
	private Button _sidebarLogsBtn;

	private void SetupModeMenu(Control root)
	{
		_menuOverlay = new ColorRect
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect,
			Color = ColBaseCanvas,
			Visible = false
		};
		root.AddChild(_menuOverlay);

		// ── Top chrome bar ──────────────────────────────────────────────────
		var topBar = new PanelContainer
		{
			Position = new Vector2(0, 0),
			Size = new Vector2(_viewportSize.X, 36)
		};
		topBar.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColPanelBase, ColTrenchBorder, 1));
		_menuOverlay.AddChild(topBar);

		var topBarMargin = CreateMargin(10, 10, 6, 6);
		topBar.AddChild(topBarMargin);
		var topBarRow = new HBoxContainer();
		topBarRow.AddThemeConstantOverride("separation", 10);
		topBarMargin.AddChild(topBarRow);

		// Logo badge area (left)
		var logoBadge = new HBoxContainer();
		logoBadge.AddThemeConstantOverride("separation", 6);
		topBarRow.AddChild(logoBadge);

		var logoIcon = MakeLabel("⊞", 13, ColGold);
		logoBadge.AddChild(logoIcon);
		var logoTitle = MakeLabel("Battle Tank Eagle Crest", 11, ColTextMuted);
		logoBadge.AddChild(logoTitle);

		var sep1 = MakeLabel("|", 11, ColTrenchBorder);
		topBarRow.AddChild(sep1);

		var mainTitle = MakeLabel("BATTLE TANK: DEFEND EAGLE BASE", 13, ColGoldBright);
		mainTitle.AddThemeConstantOverride("outline_size", 0);
		topBarRow.AddChild(mainTitle);

		var spacer = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		topBarRow.AddChild(spacer);

		var statusDot = MakeLabel("● GRID ACTIVE", 11, ColGold);
		topBarRow.AddChild(statusDot);

		// ── Bottom chrome bar ───────────────────────────────────────────────
		var botBar = new PanelContainer
		{
			Position = new Vector2(0, _viewportSize.Y - 46),
			Size = new Vector2(_viewportSize.X, 46)
		};
		botBar.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColPanelBase, ColTrenchBorder, 1));
		_menuOverlay.AddChild(botBar);

		var botMargin = CreateMargin(14, 14, 4, 18);
		botBar.AddChild(botMargin);
		var botRow = new HBoxContainer();
		botRow.AddThemeConstantOverride("separation", 0);
		botMargin.AddChild(botRow);

		var engBox = new PanelContainer();
		engBox.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColSurfaceElevated, ColTrenchBorder, 1));
		var engMargin = CreateMargin(8, 8, 2, 2);
		engBox.AddChild(engMargin);
		engMargin.AddChild(MakeLabel("ENGINE: GODOT 4.7  •  1-2 PLAYERS CO-OP READY", 10, ColCyan));
		botRow.AddChild(engBox);

		var botSpacer = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		botRow.AddChild(botSpacer);

		int topScore = 0;
		try
		{
			var scores = _saveStorage?.LoadHighScores(GameConfig.HighScoresPath);
			if (scores != null && scores.Count > 0) topScore = scores[0].Score;
		}
		catch (SaveCorruptedException) { }

		var hiBox = new PanelContainer();
		hiBox.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColSurfaceElevated, ColGold, 1));
		var hiMargin = CreateMargin(8, 8, 2, 2);
		hiBox.AddChild(hiMargin);
		hiMargin.AddChild(MakeLabel($"HI-SCORE: {topScore:N0}", 10, ColGold));
		botRow.AddChild(hiBox);

		// ── Bottom status line ──────────────────────────────────────────────
		var statusLine = MakeLabel(
			"BEZEL RETICLE: LAT 10°48'06.9\"N  LONG 106°42'02.9\"E  //  SECTOR 04" +
			"        VERSION V1.0.0 // COIN-OP REVISION        STATUS: DEFENDING EAGLE HQ",
			9, ColTextMuted);
		statusLine.Position = new Vector2(14, _viewportSize.Y - 18);
		_menuOverlay.AddChild(statusLine);

		// ── Sidebar (left) ──────────────────────────────────────────────────
		float sidebarW = 170f;
		float sidebarTop = 36f;
		float sidebarH = _viewportSize.Y - 46f - sidebarTop;

		var sidebar = new PanelContainer
		{
			Position = new Vector2(0, sidebarTop),
			Size = new Vector2(sidebarW, sidebarH)
		};
		sidebar.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColPanelBase, ColTrenchBorder, 1));
		_menuOverlay.AddChild(sidebar);

		var sideMargin = CreateMargin(0, 0, 10, 0);
		sidebar.AddChild(sideMargin);
		var sideBox = new VBoxContainer();
		sideBox.AddThemeConstantOverride("separation", 0);
		sideMargin.AddChild(sideBox);

		// Sidebar header
		var sideHeader = new PanelContainer();
		sideHeader.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColSurfaceElevated, ColTrenchBorder, 1));
		var shm = CreateMargin(14, 14, 8, 8);
		sideHeader.AddChild(shm);
		shm.AddChild(MakeLabel("TACTICAL NET", 10, ColTextMuted));
		sideBox.AddChild(sideHeader);

		// Sidebar nav buttons — clicking them switches pages
		_sidebarPlayBtn   = CreateSidebarNavBtn("⊞ MISSION COMBAT",  true);
		_sidebarTelBtn    = CreateSidebarNavBtn("◎ BASE TELEMETRY",  false);
		_sidebarHangarBtn = CreateSidebarNavBtn("⊛ TANK HANGAR",     false);
		_sidebarLogsBtn   = CreateSidebarNavBtn("⊙ RECORD LOGS",     false);

		_sidebarPlayBtn.Pressed   += () => { SetSidebarActive(_sidebarPlayBtn);   ShowMenuPage(_mainMenuPage); };
		_sidebarTelBtn.Pressed    += () => { SetSidebarActive(_sidebarTelBtn);    ShowMenuPage(_howToPlayPage); };
		_sidebarHangarBtn.Pressed += () => { SetSidebarActive(_sidebarHangarBtn); ShowMenuPage(_modeSelectPage); };
		_sidebarLogsBtn.Pressed   += () =>
		{
			SetSidebarActive(_sidebarLogsBtn);
			RefreshHighScoresText();
			ShowMenuPage(_highScoresPage);
		};

		sideBox.AddChild(_sidebarPlayBtn);
		sideBox.AddChild(_sidebarTelBtn);
		sideBox.AddChild(_sidebarHangarBtn);
		sideBox.AddChild(_sidebarLogsBtn);

		// ── Tactical status bar (below top bar, right of sidebar) ──────────
		float contentX = sidebarW;
		float contentTop = 36f;
		float contentW = _viewportSize.X - sidebarW;

		var tacBar = new PanelContainer
		{
			Position = new Vector2(contentX, contentTop),
			Size = new Vector2(contentW, 28)
		};
		tacBar.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColSurfaceElevated, ColTrenchBorder, 1));
		_menuOverlay.AddChild(tacBar);

		var tacMargin = CreateMargin(12, 12, 5, 5);
		tacBar.AddChild(tacMargin);
		var tacRow = new HBoxContainer();
		tacRow.AddThemeConstantOverride("separation", 10);
		tacMargin.AddChild(tacRow);

		var tacDot = MakeLabel("● DEFENSE SYS ONLINE", 10, ColGold);
		tacRow.AddChild(tacDot);
		var tacSep = MakeLabel("|", 10, ColTrenchBorder);
		tacRow.AddChild(tacSep);
		var tacGrid = MakeLabel("TACTICAL GRID 04", 10, ColTextMuted);
		tacRow.AddChild(tacGrid);

		var tacSpacer = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		tacRow.AddChild(tacSpacer);

		var creditLbl = MakeLabel("CREDIT 02", 10, ColTextMuted);
		tacRow.AddChild(creditLbl);
		var readyBadge = new PanelContainer();
		readyBadge.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColSurfaceElevated, ColCyan, 1));
		var rbm = CreateMargin(5, 5, 1, 1);
		readyBadge.AddChild(rbm);
		rbm.AddChild(MakeLabel("⬡ READY", 9, ColCyan));
		tacRow.AddChild(readyBadge);

		// ── Center card area ────────────────────────────────────────────────
		float cardAreaTop = contentTop + 28f;
		float cardAreaH = _viewportSize.Y - 46f - cardAreaTop;

		var cardCenter = new CenterContainer
		{
			Position = new Vector2(contentX, cardAreaTop),
			Size = new Vector2(contentW, cardAreaH)
		};
		_menuOverlay.AddChild(cardCenter);

		var card = new PanelContainer();
		card.AddThemeStyleboxOverride("panel", CreateSharpStyle(
			new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.96f), ColTrenchBorder, 2));
		cardCenter.AddChild(card);
		AddLBrackets(card, ColGold, 14, 2);

		var cardMargin = CreateMargin(32, 32, 24, 24);
		card.AddChild(cardMargin);

		var cardHost = new VBoxContainer();
		cardMargin.AddChild(cardHost);

		// ── Main Menu page ──────────────────────────────────────────────────
		_mainMenuPage = new VBoxContainer
		{
			CustomMinimumSize = new Vector2(360, 0),
			Visible = true
		};
		_mainMenuPage.AddThemeConstantOverride("separation", 10);
		cardHost.AddChild(_mainMenuPage);

		// Logo badge (circle + tank icon)
		var logoArea = new CenterContainer();
		_mainMenuPage.AddChild(logoArea);
		var logoBg = new PanelContainer();
		logoBg.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColSurfaceElevated, ColGold, 2));
		logoArea.AddChild(logoBg);
		var lbm = CreateMargin(16, 16, 12, 12);
		logoBg.AddChild(lbm);
		var tankIcon = MakeLabel("▣", 32, ColGold); // tank-like pixel symbol
		tankIcon.HorizontalAlignment = HorizontalAlignment.Center;
		lbm.AddChild(tankIcon);

		// Tag
		var tagLbl = MakeLabel("◆ TACTICAL PROTOCOL SECTOR 04 ◆", 10, ColCyan);
		tagLbl.HorizontalAlignment = HorizontalAlignment.Center;
		_mainMenuPage.AddChild(tagLbl);

		// Title
		var titleLbl = MakeLabel("BATTLE TANK", 28, ColGoldBright);
		titleLbl.HorizontalAlignment = HorizontalAlignment.Center;
		titleLbl.AddThemeColorOverride("font_outline_color", new Color(0.6f, 0.35f, 0f, 0.8f));
		titleLbl.AddThemeConstantOverride("outline_size", 4);
		_mainMenuPage.AddChild(titleLbl);

		// Subtitle
		var subLbl = MakeLabel("DEFEND THE EAGLE BASE • 10 WAVES CAMPAIGN", 10, ColTextMuted);
		subLbl.HorizontalAlignment = HorizontalAlignment.Center;
		_mainMenuPage.AddChild(subLbl);

		// Divider
		_mainMenuPage.AddChild(new ColorRect
		{
			CustomMinimumSize = new Vector2(360, 2),
			Color = new Color(ColGold.R, ColGold.G, ColGold.B, 0.4f)
		});

		// Buttons — matching menu.png layout + preserving Continue/Load & High Scores
		AddMenuButton(_mainMenuPage, "▶  ENGAGE COMBAT           [START]", () => ShowMenuPage(_modeSelectPage), MenuBtnStyle.GoldPrimary, 360);
		AddMenuButton(_mainMenuPage, "↻  CONTINUE / LOAD          [SAVE]", TryLoadSavedGameFromMenu, MenuBtnStyle.Cyan, 360);
		AddMenuButton(_mainMenuPage, "★  HIGH SCORES              [TOP]", () =>
		{
			SetSidebarActive(_sidebarLogsBtn);
			RefreshHighScoresText();
			ShowMenuPage(_highScoresPage);
		}, MenuBtnStyle.Steel, 360);
		AddMenuButton(_mainMenuPage, "?  HOW TO PLAY             [MANUAL]", () =>
		{
			SetSidebarActive(_sidebarTelBtn);
			ShowMenuPage(_howToPlayPage);
		}, MenuBtnStyle.Steel, 360);
		AddMenuButton(_mainMenuPage, "⏻  ABORT PROTOCOL            [ESC]", () => GetTree().Quit(), MenuBtnStyle.Crimson, 360);

		// Player mode / audio info row
		var infoRow = new HBoxContainer();
		infoRow.AddThemeConstantOverride("separation", 0);
		_mainMenuPage.AddChild(infoRow);
		var pmLbl = MakeLabel("👥 PLAYER MODE: 1P / 2P CO-OP", 10, ColTextMuted);
		infoRow.AddChild(pmLbl);
		var infoSpacer = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		infoRow.AddChild(infoSpacer);
		var audioLbl = MakeLabel("● AUDIO: NEURAL SYNTH", 10, ColCyan);
		infoRow.AddChild(audioLbl);

		_menuNoticeLabel = MakeLabel("", 11, ColAmber);
		_menuNoticeLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_mainMenuPage.AddChild(_menuNoticeLabel);

		// ── High Scores page ────────────────────────────────────────────────
		_highScoresPage = CreateMenuPage(cardHost, "◆ RECORD LOGS ◆", "BẢNG ĐIỂM CAO", "TOP 8 CHIẾN TÍCH TỐT NHẤT", 500);
		var hsPanel = new PanelContainer();
		hsPanel.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColBaseCanvas, ColTrenchBorder, 1));
		_highScoresPage.AddChild(hsPanel);
		var hsMargin = CreateMargin(16, 16, 12, 12);
		hsPanel.AddChild(hsMargin);
		_highScoresBody = MakeLabel("Chưa có dữ liệu điểm cao.", 12, ColTextMain);
		hsMargin.AddChild(_highScoresBody);
		AddMenuButton(_highScoresPage, "←  QUAY LẠI", () =>
		{
			SetSidebarActive(_sidebarPlayBtn);
			ShowMenuPage(_mainMenuPage);
		}, MenuBtnStyle.Steel, 500);

		// ── How To Play page ─────────────────────────────────────────────────
		_howToPlayPage = CreateMenuPage(cardHost, "◆ FIELD MANUAL ◆", "HƯỚNG DẪN CHƠI", "ĐIỀU KHIỂN • HÒM THÍNH • LUẬT CHƠI", 580);
		var guideBox = new PanelContainer();
		guideBox.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColBaseCanvas, ColTrenchBorder, 1));
		_howToPlayPage.AddChild(guideBox);

		var guideMargin = CreateMargin(16, 16, 14, 14);
		guideBox.AddChild(guideMargin);

		var guide = new Label
		{
			Text =
				"[ĐIỀU KHIỂN & VAI TRÒ]\n" +
				"• P1: [W A S D] Di chuyển | [Space] Bắn | [E] Skill\n" +
				"• P2: [Mũi tên] Di chuyển | [Enter] Bắn | [/] Skill\n" +
				"• SNIPER (3 HP): Nhanh, đạn xuyên, Skill tia laser 360°.\n" +
				"• TANKER (5 HP): Giáp dày, phá gạch mạnh, Skill khiên bất tử.\n\n" +
				"[NHẶT HÒM THÍNH — SUPPLY DROP]\n" +
				"• Chờ hòm rơi chạm đất → BẮN NỔ hòm → LÁI XE CHẠM VÀO (18s):\n" +
				"  + XANH LÁ (+) : Hồi +2 HP (hoặc hồi sinh ngay nếu đang gục).\n" +
				"  + XANH DƯƠNG  : Tăng +50 Nộ để nạp nhanh Skill.\n" +
				"  + VÀNG (☐)    : Hồi +2 HP Đại Bàng & xây lại 8 ô gạch.\n" +
				"  + TÍM (●)     : Overdrive 6s (chạy nhanh +25%, bắn nhanh).\n\n" +
				"[MỤC TIÊU]\n" +
				"• Bảo vệ Đại Bàng qua 10 Wave (Boss ở Wave 5 & 10).\n" +
				"• Co-op: Đứng cạnh đồng đội bị gục trong 3s để hồi sinh.",
			AutowrapMode = TextServer.AutowrapMode.WordSmart
		};
		guide.AddThemeFontSizeOverride("font_size", 12);
		guide.AddThemeConstantOverride("line_spacing", 4);
		guide.AddThemeColorOverride("font_color", ColTextMain);
		guideMargin.AddChild(guide);
		AddMenuButton(_howToPlayPage, "←  QUAY LẠI", () =>
		{
			SetSidebarActive(_sidebarPlayBtn);
			ShowMenuPage(_mainMenuPage);
		}, MenuBtnStyle.Steel, 580);

		// ── Mode Select page ─────────────────────────────────────────────────
		_modeSelectPage = CreateMenuPage(cardHost, "◆ DEPLOYMENT MODE ◆", "CHỌN CHẾ ĐỘ", "SINGLE PLAYER HOẶC CO-OP 2 NGƯỜI", 430);
		AddMenuButton(_modeSelectPage, "👤  SINGLE PLAYER  (1 NGƯỜI CHƠI)", () => ShowMenuPage(_singleRolePage), MenuBtnStyle.GoldPrimary, 430);
		AddMenuButton(_modeSelectPage, "👥  CO-OP          (2 NGƯỜI CHƠI)", () => ShowMenuPage(_coopRolePage), MenuBtnStyle.Cyan, 430);
		AddMenuButton(_modeSelectPage, "←  QUAY LẠI", () =>
		{
			SetSidebarActive(_sidebarPlayBtn);
			ShowMenuPage(_mainMenuPage);
		}, MenuBtnStyle.Steel, 430);

		// ── Single Role Select page ──────────────────────────────────────────
		_singleRolePage = CreateMenuPage(cardHost, "◆ ARMOR SELECTION ◆", "CHỌN XE TĂNG", "CHẾ ĐỘ SINGLE PLAYER", 460);
		AddMenuButton(_singleRolePage, "🎯 SNIPER // MK-IV  — 3 HP • Xuyên • Laser 360°", () =>
			SelectMode(true, PlayerTank.TankRole.Sniper, PlayerTank.TankRole.Tanker), MenuBtnStyle.Cyan, 460);
		AddMenuButton(_singleRolePage, "🛡️ TANKER // HEAVY  — 5 HP • Chùm • Khiên bất tử", () =>
			SelectMode(true, PlayerTank.TankRole.Tanker, PlayerTank.TankRole.Sniper), MenuBtnStyle.Amber, 460);
		AddMenuButton(_singleRolePage, "←  QUAY LẠI", () => ShowMenuPage(_modeSelectPage), MenuBtnStyle.Steel, 460);

		// ── Co-op Role Select page ───────────────────────────────────────────
		_coopRolePage = CreateMenuPage(cardHost, "◆ SQUAD ASSIGNMENT ◆", "CHỌN VAI TRÒ", "CHẾ ĐỘ CO-OP 2 NGƯỜI", 460);
		AddMenuButton(_coopRolePage, "P1: 🎯 SNIPER   |   P2: 🛡️ TANKER", () =>
			SelectMode(false, PlayerTank.TankRole.Sniper, PlayerTank.TankRole.Tanker), MenuBtnStyle.Cyan, 460);
		AddMenuButton(_coopRolePage, "P1: 🛡️ TANKER   |   P2: 🎯 SNIPER", () =>
			SelectMode(false, PlayerTank.TankRole.Tanker, PlayerTank.TankRole.Sniper), MenuBtnStyle.Amber, 460);
		AddMenuButton(_coopRolePage, "←  QUAY LẠI", () => ShowMenuPage(_modeSelectPage), MenuBtnStyle.Steel, 460);

		ShowMenuPage(_mainMenuPage);
	}

	/// <summary>Creates a sidebar nav button styled like menu.png left panel items.</summary>
	private Button CreateSidebarNavBtn(string text, bool active)
	{
		var btn = new Button
		{
			Text = text,
			CustomMinimumSize = new Vector2(170, 38),
			MouseDefaultCursorShape = Control.CursorShape.PointingHand,
			ToggleMode = false
		};
		btn.AddThemeFontSizeOverride("font_size", 11);
		btn.AddThemeColorOverride("font_outline_color", ColOutline);
		btn.AddThemeConstantOverride("outline_size", 2);

		ApplySidebarBtnStyle(btn, active);
		return btn;
	}

	private static void ApplySidebarBtnStyle(Button btn, bool active)
	{
		Color bg    = active ? ColGold : new Color(0, 0, 0, 0);
		Color hoverBg = active ? ColGoldBright : ColSurfaceElevated;
		Color txt   = active ? ColBaseCanvas : ColTextMuted;
		Color hoverTxt = active ? ColBaseCanvas : ColTextMain;

		btn.AddThemeColorOverride("font_color", txt);
		btn.AddThemeColorOverride("font_hover_color", hoverTxt);
		btn.AddThemeColorOverride("font_pressed_color", hoverTxt);
		btn.AddThemeColorOverride("font_focus_color", hoverTxt);

		var normal = new StyleBoxFlat
		{
			BgColor = bg,
			BorderWidthLeft = active ? 3 : 0,
			BorderColor = ColGold,
			ContentMarginLeft = 14, ContentMarginRight = 10,
			ContentMarginTop = 6,   ContentMarginBottom = 6
		};
		var hover = new StyleBoxFlat
		{
			BgColor = hoverBg,
			BorderWidthLeft = 3,
			BorderColor = ColGold,
			ContentMarginLeft = 14, ContentMarginRight = 10,
			ContentMarginTop = 6,   ContentMarginBottom = 6
		};
		btn.AddThemeStyleboxOverride("normal",  normal);
		btn.AddThemeStyleboxOverride("hover",   hover);
		btn.AddThemeStyleboxOverride("pressed", hover);
		btn.AddThemeStyleboxOverride("focus",   hover);
	}

	private void SetSidebarActive(Button active)
	{
		Button[] all = { _sidebarPlayBtn, _sidebarTelBtn, _sidebarHangarBtn, _sidebarLogsBtn };
		foreach (var b in all)
		{
			if (b == null) continue;
			ApplySidebarBtnStyle(b, b == active);
		}
	}

	private void SetupPauseMenu(Control root)
	{
		_pauseOverlay = new ColorRect
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect,
			Color = new Color(ColBaseCanvas.R, ColBaseCanvas.G, ColBaseCanvas.B, 0.82f),
			Visible = false
		};
		root.AddChild(_pauseOverlay);

		var center = new CenterContainer
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect
		};
		_pauseOverlay.AddChild(center);

		var card = new PanelContainer();
		card.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColPanelBase, ColCyan, 2));
		center.AddChild(card);
		AddLBrackets(card, ColGoldBright, 12, 2);

		var margin = CreateMargin(32, 32, 24, 24);
		card.AddChild(margin);

		var box = new VBoxContainer { CustomMinimumSize = new Vector2(380, 0) };
		box.AddThemeConstantOverride("separation", 12);
		margin.AddChild(box);

		var tag = MakeLabel("◆ SYSTEM PAUSED ◆", 11, ColCyan);
		tag.HorizontalAlignment = HorizontalAlignment.Center;
		box.AddChild(tag);

		var title = MakeLabel("TẠM DỪNG", 26, ColGoldBright);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		box.AddChild(title);

		box.AddChild(new ColorRect
		{
			CustomMinimumSize = new Vector2(380, 2),
			Color = new Color(ColCyan.R, ColCyan.G, ColCyan.B, 0.45f)
		});

		AddMenuButton(box, "▶  TIẾP TỤC           [ESC / P]", ResumeGame, MenuBtnStyle.GoldPrimary, 380);
		AddMenuButton(box, "💾 LƯU TRẠNG THÁI (SAVE JSON)", SaveCurrentMatch, MenuBtnStyle.Cyan, 380);
		_muteBtn = CreateStyledButton("🔊 ÂM THANH: ĐANG BẬT", MenuBtnStyle.Steel, 380);
		_muteBtn.Pressed += () =>
		{
			_audio?.ToggleMute();
			_muteBtn.Text = (_audio != null && _audio.IsMuted) ? "🔇 ÂM THANH: ĐÃ TẮT" : "🔊 ÂM THANH: ĐANG BẬT";
		};
		box.AddChild(_muteBtn);
		AddMenuButton(box, "↻  CHƠI LẠI TRẬN NÀY", () =>
		{
			GetTree().Paused = false;
			GetTree().ReloadCurrentScene();
		}, MenuBtnStyle.Steel, 380);
		AddMenuButton(box, "⇄  ĐỔI CHẾ ĐỘ", () =>
		{
			GameConfig.ModeSelected = false;
			GetTree().Paused = false;
			GetTree().ReloadCurrentScene();
		}, MenuBtnStyle.Steel, 380);
		AddMenuButton(box, "✕  THOÁT GAME", () => GetTree().Quit(), MenuBtnStyle.Crimson, 380);
		_pauseNoticeLabel = MakeLabel("", 11, ColGreen);
		_pauseNoticeLabel.HorizontalAlignment = HorizontalAlignment.Center;
		box.AddChild(_pauseNoticeLabel);
	}

	private void SetupEndScreen(Control root)
	{
		_endOverlay = new ColorRect
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect,
			Color = new Color(ColBaseCanvas.R, ColBaseCanvas.G, ColBaseCanvas.B, 0.88f),
			Visible = false
		};
		root.AddChild(_endOverlay);

		var center = new CenterContainer
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect
		};
		_endOverlay.AddChild(center);

		_endCard = new PanelContainer();
		_endCard.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColPanelBase, ColGold, 2));
		center.AddChild(_endCard);

		var margin = CreateMargin(32, 32, 26, 26);
		_endCard.AddChild(margin);

		var box = new VBoxContainer { CustomMinimumSize = new Vector2(480, 0) };
		box.AddThemeConstantOverride("separation", 12);
		margin.AddChild(box);

		_endTagLabel = MakeLabel("MISSION DEBRIEFING", 11, ColGold);
		_endTagLabel.HorizontalAlignment = HorizontalAlignment.Center;
		box.AddChild(_endTagLabel);

		_endTitleLabel = MakeLabel("CHIẾN THẮNG!", 28, ColGoldBright);
		_endTitleLabel.HorizontalAlignment = HorizontalAlignment.Center;
		box.AddChild(_endTitleLabel);

		_endSubLabel = MakeLabel("", 13, ColTextMain);
		_endSubLabel.HorizontalAlignment = HorizontalAlignment.Center;
		box.AddChild(_endSubLabel);

		var statsPanel = new PanelContainer();
		statsPanel.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColBaseCanvas, ColTrenchBorder, 1));
		box.AddChild(statsPanel);

		var statsMargin = CreateMargin(16, 16, 12, 12);
		statsPanel.AddChild(statsMargin);

		_endStatsLabel = MakeLabel("", 13, ColTextMain);
		statsMargin.AddChild(_endStatsLabel);

		_endTipLabel = MakeLabel("", 12, ColTextMuted);
		_endTipLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		box.AddChild(_endTipLabel);

		var btnRow = new HBoxContainer();
		btnRow.AddThemeConstantOverride("separation", 12);
		box.AddChild(btnRow);

		_endRetryBtn = CreateStyledButton("[SPACE/ENTER] CHƠI LẠI", MenuBtnStyle.GoldPrimary, 260);
		_endRetryBtn.Pressed += () => GetTree().ReloadCurrentScene();
		btnRow.AddChild(_endRetryBtn);

		_endModeBtn = CreateStyledButton("[M] ĐỔI CHẾ ĐỘ", MenuBtnStyle.Steel, 208);
		_endModeBtn.Pressed += () =>
		{
			GameConfig.ModeSelected = false;
			GetTree().ReloadCurrentScene();
		};
		btnRow.AddChild(_endModeBtn);
	}

	private void ShowEndScreen(bool victory, string subtitle)
	{
		if (_endOverlay == null) return;

		_bannerPanel.Modulate = new Color(1, 1, 1, 0);
		_endOverlay.Visible = true;

		Color accent = victory ? ColGreen : ColCrimson;
		_endCard.AddThemeStyleboxOverride("panel", CreateSharpStyle(ColPanelBase, accent, 2));

		_endTagLabel.Text = victory ? "◆ PROTOCOL COMPLETE // SECTOR 04 ◆" : "◆ CRITICAL FAILURE // SECTOR 04 ◆";
		_endTagLabel.AddThemeColorOverride("font_color", accent);

		_endTitleLabel.Text = victory ? "CHIẾN THẮNG! // VICTORY" : "GAME OVER // THẤT BẠI";
		_endTitleLabel.AddThemeColorOverride("font_color", victory ? ColGreen : ColCrimson);

		_endSubLabel.Text = subtitle;

		int mins = Mathf.FloorToInt(_matchElapsed / 60f);
		int secs = Mathf.FloorToInt(_matchElapsed % 60f);
		string baseHp = _base != null ? $"{_base.CurrentHp}/{_base.MaxHp} HP" : "0/10 HP";

		_endStatsLabel.Text =
			$"• ĐIỂM SỐ       : {_score}\n" +
			$"• WAVE ĐẠT ĐƯỢC : {CurrentWave}/{MaxWaves}\n" +
			$"• ĐẠI BÀNG HQ   : {baseHp}\n" +
			$"• ĐỊCH ĐÃ DIỆT  : {_totalKills}\n" +
			$"• BOSS ĐÃ HẠ    : {_bossesDefeated}/2\n" +
			$"• THỜI GIAN     : {mins:00}:{secs:00}";

		_endTipLabel.Text = victory
			? "XUẤT SẮC! Toàn bộ 10 đợt tấn công và Final Boss đã bị tiêu diệt."
			: "MẸO: Nhặt hòm thính Vàng (☐) để hồi +2 HP Đại Bàng & xây lại 8 ô gạch bảo vệ!";
	}

	private static VBoxContainer CreateMenuPage(VBoxContainer host, string tag, string heading, string subtitle, float width)
	{
		var box = new VBoxContainer
		{
			CustomMinimumSize = new Vector2(width, 0),
			Visible = false
		};
		box.AddThemeConstantOverride("separation", 12);
		host.AddChild(box);

		var tagLbl = MakeLabel(tag, 11, ColCyan);
		tagLbl.HorizontalAlignment = HorizontalAlignment.Center;
		box.AddChild(tagLbl);

		var title = MakeLabel(heading, 28, ColGoldBright);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		box.AddChild(title);

		var sub = MakeLabel(subtitle, 11, ColTextMuted);
		sub.HorizontalAlignment = HorizontalAlignment.Center;
		box.AddChild(sub);

		box.AddChild(new ColorRect
		{
			CustomMinimumSize = new Vector2(width, 2),
			Color = new Color(ColGold.R, ColGold.G, ColGold.B, 0.4f)
		});

		return box;
	}

	private void ShowMenuPage(VBoxContainer target)
	{
		_mainMenuPage.Visible = target == _mainMenuPage;
		_howToPlayPage.Visible = target == _howToPlayPage;
		_highScoresPage.Visible = target == _highScoresPage;
		_modeSelectPage.Visible = target == _modeSelectPage;
		_singleRolePage.Visible = target == _singleRolePage;
		_coopRolePage.Visible = target == _coopRolePage;
	}

	private void ShowMenuNotice(string msg, Color col)
	{
		if (_menuNoticeLabel != null && _menuOverlay != null && _menuOverlay.Visible)
		{
			_menuNoticeLabel.Text = msg;
			_menuNoticeLabel.AddThemeColorOverride("font_color", col);
		}
		if (_pauseNoticeLabel != null && _pauseOverlay != null && _pauseOverlay.Visible)
		{
			_pauseNoticeLabel.Text = msg;
			_pauseNoticeLabel.AddThemeColorOverride("font_color", col);
		}
	}

	private void TryLoadSavedGameFromMenu()
	{
		try
		{
			var dto = _saveStorage.LoadGame(GameConfig.SaveSlotPath);
			GameConfig.PendingLoadSave = dto;
			GetTree().Paused = false;
			GetTree().ReloadCurrentScene();
		}
		catch (SaveCorruptedException ex)
		{
			ShowMenuNotice($"Không thể tải Save: {ex.Message}", ColCrimson);
		}
	}

	private void RefreshHighScoresText()
	{
		if (_highScoresBody == null) return;
		try
		{
			var list = _saveStorage.LoadHighScores(GameConfig.HighScoresPath);
			if (list.Count == 0)
			{
				_highScoresBody.Text = "Chưa có thành tích nào được ghi nhận.";
				return;
			}
			var lines = new System.Text.StringBuilder();
			int count = Math.Min(8, list.Count);
			for (int i = 0; i < count; i++)
			{
				var e = list[i];
				string status = e.Victory ? "WIN" : $"W{e.WaveReached}";
				lines.AppendLine($"#{i + 1}  [{e.Mode,-6}]  {e.Score,6} PTS  |  {status,-4}  |  {e.Kills} KILLS");
			}
			_highScoresBody.Text = lines.ToString().TrimEnd();
		}
		catch (SaveCorruptedException ex)
		{
			_highScoresBody.Text = $"Lỗi đọc bảng điểm: {ex.Message}";
		}
	}

	private static void AddMenuButton(VBoxContainer parent, string text, Action onPressed, MenuBtnStyle style, float width)
	{
		var btn = CreateStyledButton(text, style, width);
		btn.Pressed += onPressed;
		parent.AddChild(btn);
	}

	private static Button CreateStyledButton(string text, MenuBtnStyle style, float width)
	{
		var btn = new Button
		{
			Text = text,
			CustomMinimumSize = new Vector2(width, 46),
			MouseDefaultCursorShape = Control.CursorShape.PointingHand
		};
		btn.AddThemeFontSizeOverride("font_size", 14);

		(Color bg, Color hover, Color border, Color txt, Color hoverTxt) = style switch
		{
			MenuBtnStyle.GoldPrimary => (ColGold, ColGoldBright, ColGoldBright, ColBaseCanvas, ColBaseCanvas),
			MenuBtnStyle.Cyan => (ColSurfaceElevated, new Color("#15323A"), ColCyan, ColTextMain, ColCyan),
			MenuBtnStyle.Amber => (ColSurfaceElevated, new Color("#3B2814"), ColAmber, ColTextMain, ColAmber),
			MenuBtnStyle.Crimson => (new Color("#241218"), new Color("#421820"), ColCrimson, new Color("#FFB4AB"), Colors.White),
			_ => (ColSurfaceElevated, new Color("#262E3D"), ColTrenchBorder, ColTextMain, ColGoldBright)
		};

		btn.AddThemeColorOverride("font_color", txt);
		btn.AddThemeColorOverride("font_hover_color", hoverTxt);
		btn.AddThemeColorOverride("font_pressed_color", hoverTxt);
		btn.AddThemeColorOverride("font_focus_color", hoverTxt);
		if (style == MenuBtnStyle.GoldPrimary)
		{
			btn.AddThemeConstantOverride("outline_size", 0);
		}
		else
		{
			btn.AddThemeColorOverride("font_outline_color", ColOutline);
			btn.AddThemeConstantOverride("outline_size", 2);
		}

		btn.AddThemeStyleboxOverride("normal", CreateSharpStyle(bg, border, 1));
		btn.AddThemeStyleboxOverride("hover", CreateSharpStyle(hover, border, 2));
		btn.AddThemeStyleboxOverride("pressed", CreateSharpStyle(bg.Darkened(0.25f), border, 2));
		btn.AddThemeStyleboxOverride("focus", CreateSharpStyle(hover, border, 2));

		return btn;
	}

	private static StyleBoxFlat CreateSharpStyle(Color bg, Color border, int borderWidth)
	{
		return new StyleBoxFlat
		{
			BgColor = bg,
			BorderColor = border,
			BorderWidthLeft = borderWidth,
			BorderWidthRight = borderWidth,
			BorderWidthTop = borderWidth,
			BorderWidthBottom = borderWidth
		};
	}

	private static MarginContainer CreateMargin(int left, int right, int top, int bottom)
	{
		var m = new MarginContainer();
		m.AddThemeConstantOverride("margin_left", left);
		m.AddThemeConstantOverride("margin_right", right);
		m.AddThemeConstantOverride("margin_top", top);
		m.AddThemeConstantOverride("margin_bottom", bottom);
		return m;
	}

	private static Label MakeLabel(string text, int fontSize, Color color)
	{
		var lbl = new Label { Text = text };
		lbl.AddThemeFontSizeOverride("font_size", fontSize);
		lbl.AddThemeColorOverride("font_color", color);
		lbl.AddThemeColorOverride("font_outline_color", ColOutline);
		lbl.AddThemeConstantOverride("outline_size", 3);
		return lbl;
	}

	private static ProgressBar CreateBar(float minWidth, float height, Color fillColor)
	{
		var bar = new ProgressBar
		{
			CustomMinimumSize = new Vector2(minWidth, height),
			ShowPercentage = false,
			MaxValue = 100,
			Value = 100
		};
		bar.AddThemeStyleboxOverride("background", CreateSharpStyle(ColBaseCanvas, ColTrenchBorder, 1));
		bar.AddThemeStyleboxOverride("fill", CreateSharpStyle(fillColor, fillColor, 0));
		return bar;
	}

	private static void AddLBrackets(Control parent, Color color, int len, int thick)
	{
		// Top-Left, Top-Right, Bottom-Left, Bottom-Right corner L-brackets
		AddCornerBar(parent, 0, 0, len, thick, color, true, true);
		AddCornerBar(parent, 0, 0, thick, len, color, true, true);

		AddCornerBar(parent, -len, 0, len, thick, color, false, true);
		AddCornerBar(parent, -thick, 0, thick, len, color, false, true);

		AddCornerBar(parent, 0, -thick, len, thick, color, true, false);
		AddCornerBar(parent, 0, -len, thick, len, color, true, false);

		AddCornerBar(parent, -len, -thick, len, thick, color, false, false);
		AddCornerBar(parent, -thick, -len, thick, len, color, false, false);
	}

	private static void AddCornerBar(Control parent, float offX, float offY, float w, float h, Color col, bool left, bool top)
	{
		var rect = new ColorRect
		{
			Color = col,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AnchorLeft = left ? 0f : 1f,
			AnchorRight = left ? 0f : 1f,
			AnchorTop = top ? 0f : 1f,
			AnchorBottom = top ? 0f : 1f,
			OffsetLeft = offX,
			OffsetRight = offX + w,
			OffsetTop = offY,
			OffsetBottom = offY + h
		};
		parent.AddChild(rect);
	}

	private void UpdateUI()
	{
		if (_waveLabel == null) return;

		int enemiesLeft = EnemiesRemainingToSpawn + ActiveEnemyCount;
		_waveLabel.Text = $"WAVE {CurrentWave}/{MaxWaves}";
		_enemiesLeftLabel.Text = $"QUÁI:{enemiesLeft:00}";
		if (_scoreLabel != null) _scoreLabel.Text = $"ĐIỂM:{_score}";

		if (_base != null)
		{
			_baseHpBar.MaxValue = _base.MaxHp;
			_baseHpBar.Value = _base.CurrentHp;
			_baseHpLabel.Text = $"{_base.CurrentHp}/{_base.MaxHp}";
		}

		PlayerTank p1 = null, p2 = null;
		foreach (Node node in GetTree().GetNodesInGroup("players"))
		{
			if (node is PlayerTank p)
			{
				if (p.PlayerId == 1) p1 = p;
				else if (p.PlayerId == 2) p2 = p;
			}
		}

		UpdatePlayerHudSlot(_p1TopLabel, _p1RageBar, _p1SubLabel, "P1", "E", p1);
		if (!GameConfig.IsSinglePlayer)
		{
			UpdatePlayerHudSlot(_p2TopLabel, _p2RageBar, _p2SubLabel, "P2", "/", p2);
		}
	}

	private static void UpdatePlayerHudSlot(Label top, ProgressBar rageBar, Label sub, string name, string skillKey, PlayerTank p)
	{
		if (p == null)
		{
			top.Text = $"{name}: N/A";
			rageBar.Value = 0;
			sub.Text = "";
			return;
		}

		string role = p.Role == PlayerTank.TankRole.Sniper ? "SNIPER" : "TANKER";
		Color roleColor = p.Role == PlayerTank.TankRole.Sniper ? ColCyan : ColAmber;
		top.Text = $"{name} [{role}]";
		top.AddThemeColorOverride("font_color", roleColor);

		rageBar.MaxValue = PlayerTank.MaxRage;
		rageBar.Value = p.IsSkillActive ? PlayerTank.MaxRage : p.CurrentRage;

		if (p.IsDead)
		{
			sub.Text = "[TỬ TRẬN]";
			sub.AddThemeColorOverride("font_color", ColCrimson);
		}
		else if (p.IsDowned)
		{
			sub.Text = $"[CẦU CỨU {Mathf.CeilToInt(p.CurrentDownedTimer)}s]";
			sub.AddThemeColorOverride("font_color", ColGoldBright);
		}
		else
		{
			string skill = p.IsSkillActive
				? "SKILL ON!"
				: (p.IsSkillReady ? $"READY ({skillKey})" : $"NỘ {p.CurrentRage}%");
			sub.Text = $"HP {p.CurrentHp}/{p.MaxHp} | {skill}";
			sub.AddThemeColorOverride("font_color", p.IsSkillReady || p.IsSkillActive ? ColGoldBright : ColTextMain);
		}
	}
}
