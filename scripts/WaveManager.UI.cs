using System;
using BattleTank.Core.Exceptions;
using Godot;

public partial class WaveManager
{
	// ── Battle Tank Tactical Arcade palette (matches ui tankbattle design system) ──
	private static readonly Color ColBaseCanvas = new("#080A12");
	private static readonly Color ColPanelBase = new("#121722");
	private static readonly Color ColSurfaceLow = new("#0D111B");
	private static readonly Color ColSurfaceElevated = new("#1A2130");
	private static readonly Color ColSurfaceHigh = new("#1A2130");
	private static readonly Color ColSurfaceHighest = new("#232C3F");
	private static readonly Color ColTrenchBorder = new("#3B4459");
	private static readonly Color ColOutlineVariant = new("#262D3D");
	private static readonly Color ColGold = new("#F2BF38"); // primary command gold
	private static readonly Color ColGoldBright = new("#FFD94D"); // p1 gold / hover
	private static readonly Color ColOnGold = new("#1A1400");
	private static readonly Color ColGoldContainer = new("#3F2E00");
	private static readonly Color ColOnGoldContainer = new("#FFDF99");
	private static readonly Color ColCyan = new("#4DB8FF"); // secondary / Sniper
	private static readonly Color ColOnCyan = new("#001E30");
	private static readonly Color ColCyanContainer = new("#003450");
	private static readonly Color ColOnCyanContainer = new("#CBE6FF");
	private static readonly Color ColAmber = new("#FF9933"); // tertiary / Tanker
	private static readonly Color ColOnAmber = new("#2E1500");
	private static readonly Color ColAmberContainer = new("#4C2700");
	private static readonly Color ColOnAmberContainer = new("#FFDCC2");
	private static readonly Color ColTextMain = new("#F0F0FC");
	private static readonly Color ColTextMuted = new("#AAAAB6");
	private static readonly Color ColCrimson = new("#E0483E"); // error
	private static readonly Color ColOnCrimson = new("#141414");
	private static readonly Color ColCrimsonContainer = new("#4A1210");
	private static readonly Color ColOnCrimsonContainer = new("#FFDAD6");
	private static readonly Color ColGreen = new("#2ECC71"); // success
	private static readonly Color ColOnGreen = new("#052211");
	private static readonly Color ColSupplyBlue = new("#3B82F6");
	private static readonly Color ColSupplyPurple = new("#A855F7");
	private static readonly Color ColP1Gold = new("#FFD94D");
	private static readonly Color ColP2Cyan = new("#4DCBFF");
	private static readonly Color ColOnP2Cyan = new("#001E30");
	private static readonly Color ColOutline = new("#080A12");

	private enum BtnKind
	{
		Primary,
		Secondary,
		Destructive,
		Steel,
		Sniper,
		Tanker
	}

	private enum FontKind
	{
		DisplayBold,
		DisplaySemi,
		DisplayMedium,
		MonoBold,
		MonoMedium
	}

	// Fonts (Chakra Petch + Source Code Pro) loaded from assets/fonts
	private FontFile _fontDisplayBold;
	private FontFile _fontDisplaySemi;
	private FontFile _fontDisplayMedium;
	private FontFile _fontMonoBold;
	private FontFile _fontMonoMedium;

	// HUD elements
	private PanelContainer _topHudBar;
	private Label _infoLabel;
	private Button _pauseBtn;

	private PanelContainer _bossHudBar;
	private Label _bossNameLabel;
	private ProgressBar _bossHpBar;
	private Label _bossHpValueLabel;

	private sealed class PlayerPillRefs
	{
		public bool IsP1;
		public PanelContainer Panel;
		public Label NameLabel;
		public Label HeartsLabel;
		public Label HpLabel;
		public PanelContainer RagePanel;
		public Label RageLabel;
		public Label StatusLabel;
		public StyleBoxFlat BoxNormal;
		public StyleBoxFlat BoxAlert;
		public StyleBoxFlat RageNormal;
		public StyleBoxFlat RageAlert;
		public StyleBoxFlat RageActive;
	}

	private PlayerPillRefs _p1Pill;
	private PlayerPillRefs _p2Pill;
	private PanelContainer _p1HudBox;
	private PanelContainer _p2HudBox;

	// Banner
	private PanelContainer _bannerPanel;
	private Label _bannerEyebrow;
	private Label _bannerTitle;
	private Label _bannerSub;
	private Tween _bannerTween;

	// Menu
	private ColorRect _menuOverlay;
	private PanelContainer _menuCard;
	private PanelContainer _telemetry;
	private PanelContainer _rescuePanel;
	private Label _rescueTitle, _rescueDetail;
	private ProgressBar _rescueProgress;
	private Panel _finalFrame;
	private VBoxContainer _mainMenuPage;
	private VBoxContainer _howToPlayPage;
	private VBoxContainer _highScoresPage;
	private VBoxContainer _modeSelectPage;
	private VBoxContainer _rolePage;
	private VBoxContainer _currentMenuPage;
	private Label _highScoresBody;
	private Label _menuNoticeLabel;

	// Role select state
	private bool _pendingSingle = true;
	private TankRole _pendingP1Role = TankRole.Sniper;
	private PanelContainer _sniperCard;
	private PanelContainer _tankerCard;
	private PanelContainer _sniperTagPanel;
	private PanelContainer _tankerTagPanel;
	private Label _sniperTagLabel;
	private Label _tankerTagLabel;
	private Button _sniperPickBtn;
	private Button _tankerPickBtn;
	private Button _swapBtn;
	private PanelContainer _singleBadgePanel;

	// Pause
	private ColorRect _pauseOverlay;
	private Label _pauseNoticeLabel;
	private Button _muteBtn;

	// End screen
	private ColorRect _endOverlay;
	private PanelContainer _endCard;
	private Label _endTagLabel;
	private Label _endTitleLabel;
	private Label _endSubLabel;
	private Label _endStatsLabel;
	private Label _endTipLabel;
	private Button _endRetryBtn;
	private Button _endModeBtn;

	// ============================================================
	// SETUP
	// ============================================================
	private void SetupUI()
	{
		LoadFonts();

		_uiLayer = new CanvasLayer { ProcessMode = ProcessModeEnum.Always };
		AddChild(_uiLayer);

		var rootControl = new Control
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_uiLayer.AddChild(rootControl);

		SetupInGameHud(rootControl);
		SetupBanner(rootControl);
		SetupModeMenu(rootControl);
		SetupPauseMenu(rootControl);
		SetupEndScreen(rootControl);
	}

	private void LoadFonts()
	{
		_fontDisplayBold = GD.Load<FontFile>("res://assets/fonts/ChakraPetch-Bold.ttf");
		_fontDisplaySemi = GD.Load<FontFile>("res://assets/fonts/ChakraPetch-SemiBold.ttf");
		_fontDisplayMedium = GD.Load<FontFile>("res://assets/fonts/ChakraPetch-Medium.ttf");
		_fontMonoBold = GD.Load<FontFile>("res://assets/fonts/SourceCodePro-Bold.ttf");
		_fontMonoMedium = GD.Load<FontFile>("res://assets/fonts/SourceCodePro-Medium.ttf");
	}

	private FontFile GetFont(FontKind kind) => kind switch
	{
		FontKind.DisplayBold => _fontDisplayBold,
		FontKind.DisplaySemi => _fontDisplaySemi,
		FontKind.DisplayMedium => _fontDisplayMedium,
		FontKind.MonoBold => _fontMonoBold,
		_ => _fontMonoMedium
	};

	private Label MakeLabel(string text, int fontSize, Color color, FontKind font = FontKind.DisplayMedium, HorizontalAlignment align = HorizontalAlignment.Left)
	{
		var lbl = new Label
		{
			Text = text,
			HorizontalAlignment = align,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		var f = GetFont(font);
		if (f != null) lbl.AddThemeFontOverride("font", f);
		lbl.AddThemeFontSizeOverride("font_size", fontSize);
		lbl.AddThemeColorOverride("font_color", color);
		return lbl;
	}

	private static MarginContainer CreateMargin(int left, int right, int top, int bottom)
	{
		var m = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		m.AddThemeConstantOverride("margin_left", left);
		m.AddThemeConstantOverride("margin_right", right);
		m.AddThemeConstantOverride("margin_top", top);
		m.AddThemeConstantOverride("margin_bottom", bottom);
		return m;
	}

	private static StyleBoxFlat MakePanelBox(Color bg, Color border, int borderWidth, int radius = 3, int padX = 0, int padY = 0)
	{
		return new StyleBoxFlat
		{
			BgColor = bg,
			BorderColor = border,
			BorderWidthLeft = borderWidth,
			BorderWidthRight = borderWidth,
			BorderWidthTop = borderWidth,
			BorderWidthBottom = borderWidth,
			CornerRadiusTopLeft = radius,
			CornerRadiusTopRight = radius,
			CornerRadiusBottomLeft = radius,
			CornerRadiusBottomRight = radius,
			ContentMarginLeft = padX,
			ContentMarginRight = padX,
			ContentMarginTop = padY,
			ContentMarginBottom = padY
		};
	}

	private static StyleBoxFlat MakeButtonBox(Color bg, Color border, bool pressed)
	{
		return new StyleBoxFlat
		{
			BgColor = bg,
			BorderColor = border,
			BorderWidthLeft = 2,
			BorderWidthRight = 2,
			BorderWidthTop = 2,
			BorderWidthBottom = pressed ? 2 : 4,
			CornerRadiusTopLeft = 3,
			CornerRadiusTopRight = 3,
			CornerRadiusBottomLeft = 3,
			CornerRadiusBottomRight = 3,
			ContentMarginLeft = 12,
			ContentMarginRight = 12,
			ContentMarginTop = pressed ? 5 : 4,
			ContentMarginBottom = pressed ? 3 : 5
		};
	}

	private static StyleBoxFlat MakeBadgeBox(Color bg, Color border, bool withBorder)
	{
		return new StyleBoxFlat
		{
			BgColor = bg,
			BorderColor = border,
			BorderWidthLeft = withBorder ? 1 : 0,
			BorderWidthRight = withBorder ? 1 : 0,
			BorderWidthTop = withBorder ? 1 : 0,
			BorderWidthBottom = withBorder ? 1 : 0,
			CornerRadiusTopLeft = 2,
			CornerRadiusTopRight = 2,
			CornerRadiusBottomLeft = 2,
			CornerRadiusBottomRight = 2,
			ContentMarginLeft = 7,
			ContentMarginRight = 7,
			ContentMarginTop = 2,
			ContentMarginBottom = 2
		};
	}

	private static StyleBoxFlat MakePillBox(Color border)
	{
		return new StyleBoxFlat
		{
			BgColor = new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.95f),
			BorderColor = border,
			BorderWidthLeft = 2,
			BorderWidthRight = 2,
			BorderWidthTop = 2,
			BorderWidthBottom = 2,
			CornerRadiusTopLeft = 2,
			CornerRadiusTopRight = 2,
			CornerRadiusBottomLeft = 2,
			CornerRadiusBottomRight = 2
		};
	}

	private ColorRect CreateDivider(Color color, float height = 1f)
	{
		return new ColorRect
		{
			Color = color,
			CustomMinimumSize = new Vector2(0, height),
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
	}

	private void ApplyButtonStyle(Button btn, BtnKind kind)
	{
		Color bg, hoverBg, pressedBg, border, text, hoverText;
		switch (kind)
		{
			case BtnKind.Primary:
				bg = ColGold; hoverBg = ColP1Gold; pressedBg = new Color("#D9A62F"); border = ColGold; text = ColOnGold; hoverText = ColOnGold;
				break;
			case BtnKind.Secondary:
				bg = ColCyanContainer; hoverBg = ColSurfaceHighest; pressedBg = new Color("#00283D"); border = ColCyan; text = ColOnCyanContainer; hoverText = ColOnCyanContainer;
				break;
			case BtnKind.Destructive:
				bg = ColCrimsonContainer; hoverBg = new Color("#5C1714"); pressedBg = new Color("#38100E"); border = ColCrimson; text = ColOnCrimsonContainer; hoverText = ColOnCrimsonContainer;
				break;
			case BtnKind.Sniper:
				bg = ColCyan; hoverBg = ColP2Cyan; pressedBg = new Color("#3E9BE0"); border = ColCyan; text = ColOnCyan; hoverText = ColOnCyan;
				break;
			case BtnKind.Tanker:
				bg = ColAmber; hoverBg = ColGold; pressedBg = new Color("#DB7F1F"); border = ColAmber; text = ColOnAmber; hoverText = ColOnGold;
				break;
			default: // Steel
				bg = ColSurfaceElevated; hoverBg = ColSurfaceHighest; pressedBg = ColSurfaceHigh; border = ColTrenchBorder; text = ColTextMain; hoverText = ColGold;
				break;
		}

		btn.AddThemeColorOverride("font_color", text);
		btn.AddThemeColorOverride("font_hover_color", hoverText);
		btn.AddThemeColorOverride("font_pressed_color", hoverText);
		btn.AddThemeColorOverride("font_focus_color", hoverText);
		btn.AddThemeColorOverride("font_disabled_color", ColTextMuted);
		btn.AddThemeStyleboxOverride("normal", MakeButtonBox(bg, border, false));
		btn.AddThemeStyleboxOverride("hover", MakeButtonBox(hoverBg, border, false));
		btn.AddThemeStyleboxOverride("pressed", MakeButtonBox(pressedBg, border, true));
		btn.AddThemeStyleboxOverride("focus", MakeButtonBox(hoverBg, border, false));
		btn.AddThemeStyleboxOverride("disabled", MakeButtonBox(ColSurfaceElevated, ColOutlineVariant, false));
	}

	private Button CreateButton(string text, BtnKind kind, int fontSize = 13, float minHeight = 40f)
	{
		var btn = new Button
		{
			Text = text,
			CustomMinimumSize = new Vector2(0, minHeight),
			MouseDefaultCursorShape = Control.CursorShape.PointingHand,
			FocusMode = Control.FocusModeEnum.None
		};
		var font = GetFont(FontKind.DisplayBold);
		if (font != null) btn.AddThemeFontOverride("font", font);
		btn.AddThemeFontSizeOverride("font_size", fontSize);
		ApplyButtonStyle(btn, kind);
		return btn;
	}

	private PanelContainer CreateBadge(string text, Color bg, Color fg, Color border, FontKind font = FontKind.MonoBold, int fontSize = 12, bool withBorder = true)
	{
		var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		panel.AddThemeStyleboxOverride("panel", MakeBadgeBox(bg, border, withBorder));
		var lbl = MakeLabel(text, fontSize, fg, font, HorizontalAlignment.Center);
		panel.AddChild(lbl);
		return panel;
	}

	private static void MakeMouseTransparent(Control c)
	{
		c.MouseFilter = Control.MouseFilterEnum.Ignore;
		foreach (Node n in c.GetChildren())
			if (n is Control child) MakeMouseTransparent(child);
	}

	// ============================================================
	// IN-GAME HUD
	// ============================================================
	private void SetupInGameHud(Control root)
	{
		// Keep the board centered with a dedicated HUD band above and below it.
		const float band = 64f;
		float side = _viewportSize.Y - 2 * band;
		var board = Vector2.One * side;
		var offset = (_viewportSize - board) / 2;
		var camera = GetParent().GetNode<Camera2D>("Camera2D");
		camera.Zoom = board / MapDesigner.WorldSize;
		var floor = new CanvasLayer { Layer = -1 };
		AddChild(floor);
		floor.AddChild(new ColorRect { Size = _viewportSize, Color = ColBaseCanvas, MouseFilter = Control.MouseFilterEnum.Ignore });
		floor.AddChild(new UiArenaGrid { Position = offset, Size = board, MouseFilter = Control.MouseFilterEnum.Ignore });
		_finalFrame = new Panel { Position = offset - Vector2.One * 3, Size = board + Vector2.One * 6, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
		_finalFrame.AddThemeStyleboxOverride("panel", MakePanelBox(Colors.Transparent, ColCrimson, 3, 2));
		root.AddChild(_finalFrame);
		Color hudBg = new(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.95f);

		// Top-left info bar: eagle + WAVE / QUÁI CÒN / ĐẠI BÀNG / ĐIỂM
		_topHudBar = new PanelContainer
		{
			Position = new Vector2(offset.X, 17),
			Size = new Vector2(side - 120, 30),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_topHudBar.AddThemeStyleboxOverride("panel", MakePanelBox(hudBg, ColGold, 2, 2));
		root.AddChild(_topHudBar);

		var topMargin = CreateMargin(12, 12, 4, 4);
		_topHudBar.AddChild(topMargin);

		var topRow = new HBoxContainer();
		topRow.AddThemeConstantOverride("separation", 8);
		topMargin.AddChild(topRow);

		topRow.AddChild(new UiEagleMini { CustomMinimumSize = new Vector2(18, 18) });

		_infoLabel = MakeLabel("", 13, ColTextMain, FontKind.MonoBold);
		topRow.AddChild(_infoLabel);

		// Pause hint button (top-right)
		_pauseBtn = CreateButton("II  ESC / P", BtnKind.Steel, 11, 30);
		_pauseBtn.Position = new Vector2(offset.X + side - 112, 17);
		_pauseBtn.Size = new Vector2(112, 30);
		_pauseBtn.Pressed += PauseGame;
		root.AddChild(_pauseBtn);

		// Boss HP bar (below info bar, visible only during boss fights)
		_bossHudBar = new PanelContainer
		{
			Position = new Vector2(offset.X, 35),
			Size = new Vector2(side, 25),
			Visible = false,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_bossHudBar.AddThemeStyleboxOverride("panel", MakePanelBox(hudBg, ColCrimson, 2, 2));
		root.AddChild(_bossHudBar);

		var bossMargin = CreateMargin(8, 8, 3, 3);
		_bossHudBar.AddChild(bossMargin);

		var bossBox = new HBoxContainer();
		bossBox.AddThemeConstantOverride("separation", 12);
		bossMargin.AddChild(bossBox);

		var bossRow = new HBoxContainer();
		bossRow.AddThemeConstantOverride("separation", 10);
		bossBox.AddChild(bossRow);

		_bossNameLabel = MakeLabel("IRON CRAB (MINI BOSS)", 12, ColOnCrimsonContainer, FontKind.MonoBold);
		_bossNameLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		bossRow.AddChild(_bossNameLabel);

		_bossHpValueLabel = MakeLabel("60/60 HP", 12, ColTextMain, FontKind.MonoBold, HorizontalAlignment.Right);
		bossRow.AddChild(_bossHpValueLabel);

		_bossHpBar = new ProgressBar
		{
			CustomMinimumSize = new Vector2(0, 10),
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			ShowPercentage = false,
			MaxValue = 100,
			Value = 100,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		ApplyBossProgressStyle(ColCrimson);
		bossBox.AddChild(_bossHpBar);

		// Bottom player status pills
		_p1Pill = CreatePlayerPill(root, true);
		_p2Pill = CreatePlayerPill(root, false);
		_p1HudBox = _p1Pill.Panel;
		_p2HudBox = _p2Pill.Panel;

		_rescuePanel = new PanelContainer { Visible = false, Position = new Vector2(270, _viewportSize.Y - 60) };
		_rescuePanel.AddThemeStyleboxOverride("panel", MakePanelBox(hudBg, ColGreen, 2, 3, 8, 4));
		var stack = new VBoxContainer { CustomMinimumSize = new Vector2(240, 0) };
		stack.AddThemeConstantOverride("separation", 1);
		_rescueTitle = MakeLabel("", 13, ColOnCrimsonContainer, FontKind.MonoBold);
		_rescueDetail = MakeLabel("", 12, ColGreen, FontKind.MonoBold);
		_rescueProgress = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 7) };
		_rescueProgress.AddThemeStyleboxOverride("background", MakePanelBox(ColBaseCanvas, ColOutlineVariant, 1, 1));
		_rescueProgress.AddThemeStyleboxOverride("fill", MakePanelBox(ColGreen, ColGreen, 0, 1));
		stack.AddChild(_rescueTitle);
		stack.AddChild(_rescueDetail);
		stack.AddChild(_rescueProgress);
		_rescuePanel.AddChild(stack);
		MakeMouseTransparent(_rescuePanel);
		root.AddChild(_rescuePanel);
	}

	private void ApplyBossProgressStyle(Color fill)
	{
		if (_bossHpBar == null) return;
		_bossHpBar.AddThemeStyleboxOverride("background", MakePanelBox(ColBaseCanvas, ColOutlineVariant, 1, 0));
		_bossHpBar.AddThemeStyleboxOverride("fill", MakePanelBox(fill, fill, 0, 0));
	}

	private PlayerPillRefs CreatePlayerPill(Control root, bool isP1)
	{
		const float w = 258f;
		const float h = 56f;
		Color accent = isP1 ? ColP1Gold : ColP2Cyan;
		Color onAccent = isP1 ? ColOnGold : ColOnP2Cyan;

		var r = new PlayerPillRefs
		{
			IsP1 = isP1,
			BoxNormal = MakePillBox(accent),
			BoxAlert = MakePillBox(ColCrimson),
			RageNormal = MakeBadgeBox(isP1 ? ColP1Gold : ColP2Cyan, isP1 ? ColP1Gold : ColP2Cyan, false),
			RageAlert = MakeBadgeBox(ColCrimson, ColCrimson, false),
			RageActive = MakeBadgeBox(ColGold, ColGold, false)
		};

		r.Panel = new PanelContainer
		{
			Position = new Vector2(isP1 ? 6f : _viewportSize.X - 6f - w, _viewportSize.Y - 4f - h),
			Size = new Vector2(w, h),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		r.Panel.AddThemeStyleboxOverride("panel", r.BoxNormal);
		root.AddChild(r.Panel);

		var margin = CreateMargin(10, 10, 3, 3);
		r.Panel.AddChild(margin);

		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 4);
		margin.AddChild(box);

		// Row 1: name + hearts + HP
		var row1 = new HBoxContainer();
		row1.AddThemeConstantOverride("separation", 8);
		box.AddChild(row1);

		r.NameLabel = MakeLabel(isP1 ? "P1 [SNIPER]" : "P2 [TANKER]", 13, accent, FontKind.MonoBold);
		r.HeartsLabel = MakeLabel("♥♥♥", 13, ColAmber, FontKind.MonoBold);
		r.HpLabel = MakeLabel("3/3 HP", 11, ColTextMuted, FontKind.MonoBold);

		if (isP1)
		{
			row1.AddChild(r.NameLabel);
			row1.AddChild(r.HeartsLabel);
			row1.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
			row1.AddChild(r.HpLabel);
		}
		else
		{
			row1.AddChild(r.HpLabel);
			row1.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
			row1.AddChild(r.HeartsLabel);
			row1.AddChild(r.NameLabel);
		}

		// Row 2: rage badge + skill / status
		var row2 = new HBoxContainer();
		row2.AddThemeConstantOverride("separation", 6);
		box.AddChild(row2);

		r.RagePanel = new PanelContainer
		{
			MouseFilter = Control.MouseFilterEnum.Ignore,
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
		};
		r.RagePanel.AddThemeStyleboxOverride("panel", r.RageNormal);
		r.RageLabel = MakeLabel("NỘ 100%", 12, onAccent, FontKind.MonoBold, HorizontalAlignment.Center);
		r.RagePanel.AddChild(r.RageLabel);

		r.StatusLabel = MakeLabel("SKILL SẴN (E)", 12, ColGold, FontKind.MonoBold);

		if (isP1)
		{
			row2.AddChild(r.RagePanel);
			row2.AddChild(r.StatusLabel);
		}
		else
		{
			row2.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
			row2.AddChild(r.RagePanel);
			row2.AddChild(r.StatusLabel);
		}

		return r;
	}

	// ============================================================
	// BANNER
	// ============================================================
	private void SetupBanner(Control root)
	{
		_bannerPanel = new PanelContainer
		{
			Position = new Vector2(_viewportSize.X / 2f - 240f, _viewportSize.Y / 2f - 40f),
			Size = new Vector2(480, 80),
			Modulate = new Color(1, 1, 1, 0),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_bannerPanel.AddThemeStyleboxOverride("panel", MakePanelBox(
			new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.92f), ColGold, 2, 3));
		root.AddChild(_bannerPanel);

		var margin = CreateMargin(28, 28, 12, 14);
		_bannerPanel.AddChild(margin);

		var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		box.AddThemeConstantOverride("separation", 5);
		margin.AddChild(box);

		_bannerEyebrow = MakeLabel("", 12, ColCrimson, FontKind.MonoBold, HorizontalAlignment.Center);
		box.AddChild(_bannerEyebrow);

		_bannerTitle = MakeLabel("", 28, ColGold, FontKind.DisplayBold, HorizontalAlignment.Center);
		box.AddChild(_bannerTitle);

		_bannerSub = MakeLabel("", 12, ColTextMain, FontKind.MonoBold, HorizontalAlignment.Center);
		_bannerSub.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_bannerSub.CustomMinimumSize = new Vector2(420, 0);
		box.AddChild(_bannerSub);
	}

	private void RefreshBannerLayout()
	{
		if (_bannerPanel == null) return;
		float h = Mathf.Max(56f, _bannerPanel.GetCombinedMinimumSize().Y);
		_bannerPanel.Size = new Vector2(480f, h);
		_bannerPanel.Position = (_viewportSize - _bannerPanel.Size) * 0.5f;
	}

	private void ShowGameBanner(string eyebrow, Color eyebrowColor, string title, Color titleColor, string sub, Color borderColor, bool fadeAfter)
	{
		if (_bannerPanel == null) return;
		if (_bannerTween != null)
		{
			_bannerTween.Kill();
			_bannerTween = null;
		}

		_bannerEyebrow.Text = eyebrow ?? "";
		_bannerEyebrow.AddThemeColorOverride("font_color", eyebrowColor);
		_bannerEyebrow.Visible = !string.IsNullOrEmpty(eyebrow);

		_bannerTitle.Text = title ?? "";
		_bannerTitle.AddThemeColorOverride("font_color", titleColor);

		_bannerSub.Text = sub ?? "";
		_bannerSub.Visible = !string.IsNullOrEmpty(sub);

		_bannerPanel.AddThemeStyleboxOverride("panel", MakePanelBox(
			new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.92f), borderColor, 2, 3));
		RefreshBannerLayout();
		_bannerPanel.Modulate = Colors.White;

		if (fadeAfter)
		{
			_bannerTween = CreateTween();
			_bannerTween.TweenInterval(1.9f);
			_bannerTween.TweenProperty(_bannerPanel, "modulate:a", 0.0f, 0.45f);
		}
	}

	private void ShowBannerText(string text, Color color, bool fadeAfter)
	{
		string[] lines = (text ?? "").Split('\n');
		string title = lines.Length > 0 ? lines[0] : "";
		string sub = lines.Length > 1 ? string.Join(" • ", lines, 1, lines.Length - 1).Trim() : "";
		ShowGameBanner("", color, title, color, sub, color, fadeAfter);
	}

	private void ShowIntermissionBanner(int seconds, int nextWave, string bossWarning)
	{
		if (_bannerPanel == null) return;
		if (_bannerPanel.Modulate.A < 0.99f)
		{
			if (_bannerTween != null)
			{
				_bannerTween.Kill();
				_bannerTween = null;
			}
			_bannerPanel.Modulate = Colors.White;
		}

		string title = $"WAVE {nextWave} SAU {seconds}s";
		string sub = string.IsNullOrEmpty(bossWarning)
			? "ĐẠI BÀNG +1 HP • XÂY LẠI TỐI ĐA 8 Ô GẠCH BẢO VỆ"
			: $"{bossWarning} • CHUẨN BỊ CHIẾN ĐẤU";

		if (_bannerEyebrow.Text != "NGHỈ GIỮA ĐỢT" || _bannerTitle.Text != title || _bannerSub.Text != sub)
		{
			_bannerEyebrow.Text = "NGHỈ GIỮA ĐỢT";
			_bannerEyebrow.AddThemeColorOverride("font_color", ColCyan);
			_bannerEyebrow.Visible = true;
			_bannerTitle.Text = title;
			_bannerTitle.AddThemeColorOverride("font_color", ColTextMain);
			_bannerSub.Text = sub;
			_bannerSub.Visible = true;
			_bannerPanel.AddThemeStyleboxOverride("panel", MakePanelBox(
				new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.92f), ColCyan, 2, 3));
			RefreshBannerLayout();
		}
	}

	// ============================================================
	// MENU OVERLAY
	// ============================================================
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
		_menuOverlay.AddChild(new UiTacticalBackground());

		var center = new CenterContainer
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect
		};
		_menuOverlay.AddChild(center);

		var column = new VBoxContainer { CustomMinimumSize = new Vector2(672, 0) };
		column.AddThemeConstantOverride("separation", 24);
		center.AddChild(column);

		// Top telemetry strip
		var strip = new PanelContainer { CustomMinimumSize = new Vector2(672, 30) };
		strip.AddThemeStyleboxOverride("panel", MakePanelBox(new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.9f), ColOutlineVariant, 1, 2));
		var stripMargin = CreateMargin(10, 10, 4, 4);
		strip.AddChild(stripMargin);
		var stripRow = new HBoxContainer();
		stripMargin.AddChild(stripRow);

		var sysLabel = MakeLabel("SYS // 800×800PX • 1:1 ARCADE", 12, ColTextMuted, FontKind.MonoBold);
		sysLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		stripRow.AddChild(sysLabel);
		stripRow.AddChild(CreateBadge("1P / 2P CO-OP", ColCyanContainer, ColOnCyanContainer, ColCyan, FontKind.MonoBold, 12, true));
		column.AddChild(strip);
		_telemetry = strip;

		// Main framed card
		_menuCard = new PanelContainer();
		var frame = MakePanelBox(new Color(ColPanelBase, 0.95f), ColGold, 2, 3);
		frame.ShadowColor = new Color(ColGold, 0.14f);
		frame.ShadowSize = 12;
		_menuCard.AddThemeStyleboxOverride("panel", frame);
		column.AddChild(_menuCard);

		var cardMargin = CreateMargin(24, 24, 24, 24);
		_menuCard.AddChild(cardMargin);

		var host = new VBoxContainer();
		cardMargin.AddChild(host);

		_mainMenuPage = BuildMainMenuPage();
		_howToPlayPage = BuildHowToPlayPage();
		_highScoresPage = BuildHighScoresPage();
		_modeSelectPage = BuildModeSelectPage();
		_rolePage = BuildRolePage();

		VBoxContainer[] pages = { _mainMenuPage, _howToPlayPage, _highScoresPage, _modeSelectPage, _rolePage };
		foreach (var page in pages)
		{
			page.Visible = false;
			page.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
			host.AddChild(page);
		}

		_currentMenuPage = _mainMenuPage;
		_mainMenuPage.Visible = true;
		RefreshRoleSelection();
	}

	private VBoxContainer BuildMainMenuPage()
	{
		var page = new VBoxContainer { Visible = true };
		page.AddThemeConstantOverride("separation", 16);

		var brackets = new HBoxContainer();
		brackets.AddChild(MakeLabel("[SECTOR-01]", 12, ColGold, FontKind.MonoBold));
		var engine = MakeLabel("GODOT 4.7 • C#", 12, ColTextMuted, FontKind.MonoBold, HorizontalAlignment.Right);
		engine.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		brackets.AddChild(engine);
		page.AddChild(brackets);

		var emblemCenter = new CenterContainer();
		var emblemFrame = new PanelContainer();
		emblemFrame.AddThemeStyleboxOverride("panel", MakePanelBox(ColSurfaceLow, ColGold, 2, 3));
		var emblemMargin = CreateMargin(12, 12, 12, 12);
		emblemFrame.AddChild(emblemMargin);
		emblemMargin.AddChild(new UiEagleEmblem());
		emblemCenter.AddChild(emblemFrame);
		page.AddChild(emblemCenter);

		var titleBlock = new VBoxContainer();
		titleBlock.AddThemeConstantOverride("separation", 3);
		titleBlock.AddChild(MakeLabel("BATTLE TANK", 44, ColGold, FontKind.DisplayBold, HorizontalAlignment.Center));
		titleBlock.AddChild(MakeLabel("BẢO VỆ ĐẠI BÀNG", 20, ColTextMain, FontKind.DisplaySemi, HorizontalAlignment.Center));
		titleBlock.AddChild(MakeLabel("DEFEND THE EAGLE BASE • 10 WAVES", 12, ColCyan, FontKind.MonoBold, HorizontalAlignment.Center));
		page.AddChild(titleBlock);

		var navCenter = new CenterContainer();
		var nav = new VBoxContainer { CustomMinimumSize = new Vector2(320, 0) };
		nav.AddThemeConstantOverride("separation", 14);
		navCenter.AddChild(nav);
		page.AddChild(navCenter);

		var playBtn = CreateButton("▶  PLAY", BtnKind.Primary, 16, 54);
		playBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		playBtn.Pressed += () => ShowMenuPage(_modeSelectPage);
		nav.AddChild(playBtn);

		var howBtn = CreateButton("?  HOW TO PLAY", BtnKind.Secondary, 16, 54);
		howBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		howBtn.Pressed += () => ShowMenuPage(_howToPlayPage);
		nav.AddChild(howBtn);

		var utilities = new HBoxContainer();
		utilities.AddThemeConstantOverride("separation", 12);
		var loadBtn = CreateButton("CONTINUE / LOAD", BtnKind.Steel, 12, 34);
		loadBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		loadBtn.TooltipText = "Giữ Shift khi bấm để tải bản dự phòng trước lần lưu gần nhất.";
		if (_slot.Exists)
		{
			try
			{
				var slot = _slot.Read();
				loadBtn.Text = $"TẢI • WAVE {slot.CurrentWave}";
				loadBtn.TooltipText = $"{slot.SavedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm} • {slot.Score} điểm\n" + loadBtn.TooltipText;
			}
			catch (Exception ex) when (ex is SaveCorruptedException or System.IO.IOException or UnauthorizedAccessException)
			{
				loadBtn.Text = "KIỂM TRA SAVE";
				GD.PushWarning(ex.Message);
			}
		}
		loadBtn.Pressed += TryLoadSavedGameFromMenu;
		utilities.AddChild(loadBtn);

		var hsBtn = CreateButton("HIGH SCORES", BtnKind.Steel, 12, 34);
		hsBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		hsBtn.Pressed += () =>
		{
			RefreshHighScoresText();
			ShowMenuPage(_highScoresPage);
		};
		utilities.AddChild(hsBtn);

		var exitBtn = CreateButton("×  EXIT", BtnKind.Destructive, 16, 54);
		exitBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		exitBtn.Pressed += () => GetTree().Quit();
		nav.AddChild(exitBtn);
		nav.AddChild(utilities);

		_menuNoticeLabel = MakeLabel("", 12, ColAmber, FontKind.MonoMedium, HorizontalAlignment.Center);
		_menuNoticeLabel.Visible = false;
		_menuNoticeLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		page.AddChild(_menuNoticeLabel);

		page.AddChild(CreateDivider(ColOutlineVariant));

		var foot = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		foot.AddThemeConstantOverride("separation", 14);
		foot.AddChild(MakeLabel("P1: WASD + SPACE + E", 12, ColP1Gold, FontKind.MonoBold));
		foot.AddChild(MakeLabel("|", 12, ColTextMuted, FontKind.MonoBold));
		foot.AddChild(MakeLabel("P2: ARROWS + ENTER + /", 12, ColP2Cyan, FontKind.MonoBold));
		page.AddChild(foot);

		return page;
	}

	private VBoxContainer CreatePage(string eyebrow, string title, string subtitle, int titleSize = 32, Color? titleColor = null)
	{
		var page = new VBoxContainer { Visible = false };
		page.AddThemeConstantOverride("separation", 6);

		page.AddChild(MakeLabel(eyebrow, 12, ColGold, FontKind.MonoBold, HorizontalAlignment.Center));
		page.AddChild(MakeLabel(title, titleSize, titleColor ?? ColTextMain, FontKind.DisplayBold, HorizontalAlignment.Center));
		if (!string.IsNullOrEmpty(subtitle))
		{
			var sub = MakeLabel(subtitle, 14, ColTextMuted, FontKind.DisplayMedium, HorizontalAlignment.Center);
			sub.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			page.AddChild(sub);
		}
		return page;
	}

	private VBoxContainer BuildHowToPlayPage()
	{
		var page = new VBoxContainer();
		var header = new HBoxContainer();
		var heading = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		heading.AddChild(MakeLabel("HƯỚNG DẪN CHƠI", 28, ColGold, FontKind.DisplayBold));
		heading.AddChild(MakeLabel("HOW TO PLAY • BATTLE TANK TACTICAL BRIEFING", 12, ColTextMuted, FontKind.MonoBold));
		header.AddChild(heading);
		var close = CreateButton("×", BtnKind.Steel, 22, 36);
		close.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
		close.Pressed += () => ShowMenuPage(_mainMenuPage);
		header.AddChild(close);
		page.AddChild(header);
		page.AddThemeConstantOverride("separation", 9);

		// Section 1: controls & roles
		var section1 = AddSection(page, "1. ĐIỀU KHIỂN & VAI TRÒ");
		var controlsRow = new HBoxContainer();
		controlsRow.AddThemeConstantOverride("separation", 8);
		section1.AddChild(controlsRow);
		controlsRow.AddChild(BuildControlBox("PLAYER 1 (VÀNG)", new[] { "Di chuyển: W A S D", "Bắn: SPACE | Skill: E" }, ColP1Gold));
		controlsRow.AddChild(BuildControlBox("PLAYER 2 (CO-OP)", new[] { "Di chuyển: ↑ ↓ ← →", "Bắn: ENTER | Skill: /" }, ColP2Cyan));

		var roleInfo = MakeLabel(
			"SNIPER: 3 HP, chạy nhanh, đạn xuyên phá đạn địch, Skill Laser 360°.\n" +
			"TANKER: 5 HP, bắn 4 tia hình quạt, Skill Khiên Bất Tử 5s.",
			12, ColTextMuted, FontKind.DisplayMedium);
		roleInfo.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		section1.AddChild(roleInfo);

		// Section 2: supply drops
		var section2 = AddSection(page, "2. HÒM THÍNH (SUPPLY DROP)");
		var flow = MakeLabel("Rơi dù → Bắn nổ → Nhặt (18s)", 11, ColTextMuted, FontKind.MonoMedium, HorizontalAlignment.Right);
		section2.AddChild(flow);

		var dropsRow = new HBoxContainer();
		dropsRow.AddThemeConstantOverride("separation", 8);
		section2.AddChild(dropsRow);
		dropsRow.AddChild(BuildDropCard("+", "+2 HP", "Hoặc hồi sinh ngay nếu gục.", ColGreen, ColOnGreen, ColGreen, ColGreen));
		dropsRow.AddChild(BuildDropCard("N", "+50 NỘ", "Nạp nhanh thanh Skill 100%.", ColSupplyBlue, ColTextMain, ColCyan, ColSupplyBlue));
		dropsRow.AddChild(BuildDropCard("[]", "CĂN CỨ", "+2 HP Đại Bàng & 8 gạch.", ColGold, ColOnGold, ColGold, ColGold));
		dropsRow.AddChild(BuildDropCard("●", "OVERDRIVE", "6s: +25% chạy & bắn nhanh.", ColSupplyPurple, ColTextMain, ColTextMain, ColSupplyPurple));

		// Section 3: objective & revive
		var section3 = AddSection(page, "3. MỤC TIÊU & HỒI SINH");
		var objective = MakeLabel(
			$"Bảo vệ Đại Bàng ({_balance.BaseMaxHp} HP) qua 10 wave trên 7 bản đồ. Tiêu diệt Mini Boss Iron Crab (Wave 5) và Final Boss Eagle Reaper (Wave 10).",
			12, ColTextMain, FontKind.DisplayMedium);
		objective.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		section3.AddChild(objective);

		var revive = MakeLabel(
			"Co-op Hồi sinh: Khi 0 HP, xe gục trong 15s. Đồng đội đứng trong phạm vi 32 px liên tục 3.0s sẽ hồi sinh đầy máu.",
			12, ColTextMuted, FontKind.DisplayMedium);
		revive.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		section3.AddChild(revive);

		AddPageFooter(page, "ESC ĐỂ ĐÓNG");
		return page;
	}

	private VBoxContainer AddSection(VBoxContainer page, string title)
	{
		var panel = new PanelContainer();
		panel.AddThemeStyleboxOverride("panel", MakePanelBox(ColSurfaceLow, ColOutlineVariant, 1, 2));
		var margin = CreateMargin(12, 12, 8, 9);
		panel.AddChild(margin);
		var content = new VBoxContainer();
		content.AddThemeConstantOverride("separation", 6);
		margin.AddChild(content);
		content.AddChild(MakeLabel(title, 15, ColGold, FontKind.DisplaySemi));
		page.AddChild(panel);
		return content;
	}

	private PanelContainer BuildControlBox(string heading, string[] lines, Color accent)
	{
		var panel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		panel.AddThemeStyleboxOverride("panel", MakePanelBox(ColPanelBase, new Color(accent.R, accent.G, accent.B, 0.4f), 1, 2));
		var margin = CreateMargin(9, 9, 6, 7);
		panel.AddChild(margin);
		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 2);
		margin.AddChild(box);
		box.AddChild(MakeLabel(heading, 12, accent, FontKind.MonoBold));
		foreach (string line in lines)
			box.AddChild(MakeLabel(line, 12, ColTextMain, FontKind.MonoMedium));
		return panel;
	}

	private PanelContainer BuildDropCard(string glyph, string title, string desc, Color badgeBg, Color badgeFg, Color titleColor, Color border)
	{
		var panel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		panel.AddThemeStyleboxOverride("panel", MakePanelBox(ColPanelBase, border, 1, 2));
		var margin = CreateMargin(8, 8, 7, 8);
		panel.AddChild(margin);
		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 3);
		margin.AddChild(box);

		var badge = CreateBadge(glyph, badgeBg, badgeFg, badgeBg, FontKind.MonoBold, 12, false);
		badge.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
		badge.CustomMinimumSize = new Vector2(26, 24);
		box.AddChild(badge);

		box.AddChild(MakeLabel(title, 12, titleColor, FontKind.MonoBold));
		var descLbl = MakeLabel(desc, 11, ColTextMuted, FontKind.DisplayMedium);
		descLbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		box.AddChild(descLbl);
		return panel;
	}

	private void AddPageFooter(VBoxContainer page, string hint)
	{
		page.AddChild(CreateDivider(ColOutlineVariant));
		var footer = new HBoxContainer();
		var backBtn = CreateButton("←  QUAY LẠI", BtnKind.Steel, 13, 38);
		backBtn.Pressed += () => ShowMenuPage(_mainMenuPage);
		footer.AddChild(backBtn);
		var spacer = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		footer.AddChild(spacer);
		if (!string.IsNullOrEmpty(hint))
			footer.AddChild(MakeLabel(hint, 12, ColTextMuted, FontKind.MonoBold));
		page.AddChild(footer);
	}

	private VBoxContainer BuildHighScoresPage()
	{
		var page = CreatePage("◆ RECORD LOGS ◆", "BẢNG ĐIỂM CAO", "TOP 8 CHIẾN TÍCH TỐT NHẤT", 32);
		page.AddThemeConstantOverride("separation", 10);

		var panel = new PanelContainer();
		panel.AddThemeStyleboxOverride("panel", MakePanelBox(ColSurfaceLow, ColOutlineVariant, 1, 2));
		var margin = CreateMargin(16, 16, 12, 12);
		panel.AddChild(margin);

		_highScoresBody = MakeLabel("Chưa có dữ liệu điểm cao.", 12, ColTextMain, FontKind.MonoMedium);
		margin.AddChild(_highScoresBody);
		page.AddChild(panel);

		AddPageFooter(page, "ESC ĐỂ QUAY LẠI");
		return page;
	}

	private VBoxContainer BuildModeSelectPage()
	{
		var page = CreatePage("BƯỚC 1 / 2 • THIẾT LẬP CHIẾN DỊCH", "CHỌN CHẾ ĐỘ",
			"Chọn chiến đấu đơn độc hoặc phối hợp 2 người trên cùng bàn phím.");
		page.AddThemeConstantOverride("separation", 12);

		var divider = CreateDivider(ColOutlineVariant);
		page.AddChild(divider);

		var cards = new HBoxContainer();
		cards.AddThemeConstantOverride("separation", 16);
		page.AddChild(cards);

		var singleCard = BuildModeCard(true);
		singleCard.Pressed += () =>
		{
			_pendingSingle = true;
			_pendingP1Role = TankRole.Sniper;
			RefreshRoleSelection();
			ShowMenuPage(_rolePage);
		};
		cards.AddChild(singleCard);

		var coopCard = BuildModeCard(false);
		coopCard.Pressed += () =>
		{
			_pendingSingle = false;
			_pendingP1Role = TankRole.Sniper;
			RefreshRoleSelection();
			ShowMenuPage(_rolePage);
		};
		cards.AddChild(coopCard);

		var footer = new HBoxContainer();
		var backBtn = CreateButton("←  QUAY LẠI", BtnKind.Steel, 13, 38);
		backBtn.Pressed += () => ShowMenuPage(_mainMenuPage);
		footer.AddChild(backBtn);
		footer.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
		footer.AddChild(MakeLabel("NHẤN CHỌN THẺ ĐỂ TIẾP TỤC", 12, ColTextMuted, FontKind.MonoBold));
		page.AddChild(footer);
		return page;
	}

	private Button BuildModeCard(bool single)
	{
		Color accent = single ? ColGold : ColCyan;
		Color iconBg = single ? ColGold : ColCyanContainer;
		Color iconFg = single ? ColOnGold : ColCyan;

		var btn = new Button
		{
			Text = "",
			CustomMinimumSize = new Vector2(0, 300),
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			MouseDefaultCursorShape = Control.CursorShape.PointingHand,
			FocusMode = Control.FocusModeEnum.None
		};
		var normal = MakePanelBox(ColSurfaceLow, accent, 2, 3);
		normal.BorderWidthBottom = 4;
		var hover = MakePanelBox(ColSurfaceHigh, accent, 2, 3);
		hover.BorderWidthBottom = 4;
		var pressed = MakePanelBox(ColSurfaceHigh, accent, 2, 3);
		pressed.BorderWidthBottom = 2;
		btn.AddThemeStyleboxOverride("normal", normal);
		btn.AddThemeStyleboxOverride("hover", hover);
		btn.AddThemeStyleboxOverride("pressed", pressed);
		btn.AddThemeStyleboxOverride("focus", hover);

		var overlay = new MarginContainer
		{
			AnchorLeft = 0f, AnchorTop = 0f, AnchorRight = 1f, AnchorBottom = 1f,
			OffsetLeft = 16, OffsetRight = -16, OffsetTop = 14, OffsetBottom = -14
		};
		btn.AddChild(overlay);

		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 9);
		overlay.AddChild(box);

		var top = new HBoxContainer();
		var iconPanel = new PanelContainer { CustomMinimumSize = new Vector2(34, 28) };
		iconPanel.AddThemeStyleboxOverride("panel", MakePanelBox(iconBg, iconBg, 0, 2));
		iconPanel.AddChild(new UiPlayersIcon { Solo = single, Ink = iconFg });
		top.AddChild(iconPanel);
		top.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
		top.AddChild(single
			? CreateBadge("1 PLAYER", ColGold, ColOnGold, ColGold, FontKind.MonoBold, 12, false)
			: CreateBadge("2 PLAYERS", ColCyanContainer, ColOnCyanContainer, ColCyan, FontKind.MonoBold, 12, true));
		box.AddChild(top);

		box.AddChild(MakeLabel(single ? "SINGLE" : "CO-OP", 20, accent, FontKind.DisplayBold));
		box.AddChild(MakeLabel(single ? "(1 NGƯỜI CHƠI)" : "(2 NGƯỜI CHƠI)", 12, ColTextMain, FontKind.MonoBold));

		var desc = MakeLabel(
			single
				? "Tự do chọn Sniper hoặc Tanker. Lượng lính địch & máu Boss cân bằng cho 1 người."
				: "Phối hợp Sniper & Tanker chung bàn phím. Hỗ trợ cứu đồng đội khi gục ngã.",
			13, ColTextMuted, FontKind.DisplayMedium);
		desc.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		box.AddChild(desc);

		box.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
		box.AddChild(CreateDivider(ColOutlineVariant));

		string bullets = single
			? "• Phím P1: WASD + SPACE + E\n• Boss HP: 70% (42 / 112 HP)\n• 0 HP: Tử trận ngay"
			: "• P1 (WASD) + P2 (ARROWS)\n• Boss HP: 100% (60 / 160 HP)\n• Gục 15s: Đứng gần 3.0s hồi sinh";
		box.AddChild(MakeLabel(bullets, 11, ColTextMuted, FontKind.MonoMedium));

		MakeMouseTransparent(overlay);
		return btn;
	}

	private VBoxContainer BuildRolePage()
	{
		var page = new VBoxContainer { Visible = false };
		page.AddThemeConstantOverride("separation", 10);

		var header = new HBoxContainer();
		header.AddThemeConstantOverride("separation", 10);
		var headLeft = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		headLeft.AddThemeConstantOverride("separation", 1);
		headLeft.AddChild(MakeLabel("BƯỚC 2 / 2 • CHỌN LỚP XE TĂNG", 12, ColGold, FontKind.MonoBold));
		headLeft.AddChild(MakeLabel("CHỌN VAI TRÒ", 28, ColTextMain, FontKind.DisplayBold));
		header.AddChild(headLeft);

		_swapBtn = CreateButton("CO-OP: P1 SNIPER | P2 TANKER", BtnKind.Steel, 11, 32);
		_swapBtn.Pressed += () =>
		{
			_pendingP1Role = OtherRole(_pendingP1Role);
			RefreshRoleSelection();
		};
		header.AddChild(_swapBtn);

		_singleBadgePanel = CreateBadge("SINGLE • 1 NGƯỜI CHƠI", ColGold, ColOnGold, ColGold, FontKind.DisplaySemi, 12, false);
		_singleBadgePanel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
		header.AddChild(_singleBadgePanel);
		page.AddChild(header);

		page.AddChild(CreateDivider(ColOutlineVariant));

		var cards = new HBoxContainer();
		cards.AddThemeConstantOverride("separation", 14);
		page.AddChild(cards);

		_sniperCard = BuildRoleCard(true, out _sniperTagPanel, out _sniperTagLabel, out _sniperPickBtn);
		_tankerCard = BuildRoleCard(false, out _tankerTagPanel, out _tankerTagLabel, out _tankerPickBtn);
		_sniperPickBtn.Pressed += () =>
		{
			_pendingP1Role = TankRole.Sniper;
			RefreshRoleSelection();
		};
		_tankerPickBtn.Pressed += () =>
		{
			_pendingP1Role = TankRole.Tanker;
			RefreshRoleSelection();
		};
		cards.AddChild(_sniperCard);
		cards.AddChild(_tankerCard);

		var footer = new HBoxContainer();
		footer.AddThemeConstantOverride("separation", 10);
		var backBtn = CreateButton("←  QUAY LẠI", BtnKind.Steel, 13, 38);
		backBtn.Pressed += () => ShowMenuPage(_modeSelectPage);
		footer.AddChild(backBtn);
		footer.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
		var deployBtn = CreateButton("▶  VÀO TRẬN", BtnKind.Primary, 13, 38);
		deployBtn.Pressed += () => SelectMode(_pendingSingle, _pendingP1Role, OtherRole(_pendingP1Role));
		footer.AddChild(deployBtn);
		page.AddChild(footer);

		return page;
	}

	private PanelContainer BuildRoleCard(bool sniper, out PanelContainer tagPanel, out Label tagLabel, out Button pickBtn)
	{
		Color roleColor = sniper ? ColCyan : ColAmber;
		Color roleBg = sniper ? ColCyanContainer : ColAmberContainer;
		Color roleBgText = sniper ? ColOnCyanContainer : ColOnAmberContainer;
		string roleName = sniper ? "SNIPER" : "TANKER";

		var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		card.AddThemeStyleboxOverride("panel", MakePanelBox(ColSurfaceLow, roleColor, 2, 3));
		var margin = CreateMargin(12, 12, 12, 12);
		card.AddChild(margin);

		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 8);
		margin.AddChild(box);

		// Header: title + player tag
		var head = new HBoxContainer();
		head.AddThemeConstantOverride("separation", 8);
		var title = MakeLabel(roleName, 20, roleColor, FontKind.DisplayBold);
		title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		head.AddChild(title);

		tagPanel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		tagPanel.AddThemeStyleboxOverride("panel", MakeBadgeBox(ColP1Gold, ColP1Gold, false));
		tagLabel = MakeLabel("P1 (WASD)", 12, ColOnGold, FontKind.MonoBold);
		tagPanel.AddChild(tagLabel);
		head.AddChild(tagPanel);
		box.AddChild(head);

		// Hangar art
		var stagePanel = new PanelContainer
		{
			CustomMinimumSize = new Vector2(0, 144),
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		var stageBox = MakePanelBox(new Color("#080A12"), roleColor, 1, 2);
		stageBox.ContentMarginLeft = 1;
		stageBox.ContentMarginRight = 1;
		stageBox.ContentMarginTop = 1;
		stageBox.ContentMarginBottom = 1;
		stagePanel.AddThemeStyleboxOverride("panel", stageBox);
		var art = new UiTankArt { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
		art.SetKind(sniper);
		stagePanel.AddChild(art);
		box.AddChild(stagePanel);

		// Stats
		var stats = new HBoxContainer();
		stats.AddThemeConstantOverride("separation", 4);
		box.AddChild(stats);
		var spec = sniper ? _balance.Sniper : _balance.Tanker;
		AddStatBox(stats, "MÁU", $"{spec.MaxHp} HP", roleColor);
		AddStatBox(stats, "TỐC ĐỘ", $"{spec.Speed} px/s", roleColor);
		AddStatBox(stats, "HỒI BẮN", $"{spec.ShootCooldown:0.##}s", roleColor);

		// Weapon & skill descriptions
		box.AddChild(CreateAbilityBox("ĐẠN THƯỜNG",
			sniper
				? "Tia sáng xanh trắng (480 px/s), 4 sát thương, tầm vô hạn, phá được đạn địch."
				: "4 viên đạn chùm hình quạt, tầm ngắn 135 px (320 px/s), 1 sát thương/viên.",
			ColPanelBase, ColOutlineVariant, roleColor, ColTextMain));

		box.AddChild(CreateAbilityBox(
			sniper ? "SKILL (100 NỘ): LASER GOKU 3.0s" : "SKILL (100 NỘ): KHIÊN BẤT TỬ 5.0s",
			sniper
				? "Quét xoay 360° (10 DPS), xuyên mọi mục tiêu & phá hòm thính."
				: "Tạo vòng khiên năng lượng xanh dương quanh xe, miễn nhiễm toàn bộ sát thương.",
			roleBg, roleColor, roleBgText, roleBgText));

		pickBtn = CreateButton($"CHỌN {roleName}", sniper ? BtnKind.Sniper : BtnKind.Tanker, 13, 38);
		pickBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		box.AddChild(pickBtn);

		return card;
	}

	private void AddStatBox(HBoxContainer parent, string label, string value, Color valueColor)
	{
		var panel = new PanelContainer
		{
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		panel.AddThemeStyleboxOverride("panel", MakePanelBox(ColPanelBase, ColOutlineVariant, 1, 2));
		var margin = CreateMargin(4, 4, 4, 4);
		panel.AddChild(margin);
		var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
		box.AddThemeConstantOverride("separation", 0);
		margin.AddChild(box);
		box.AddChild(MakeLabel(label, 10, ColTextMuted, FontKind.MonoMedium, HorizontalAlignment.Center));
		box.AddChild(MakeLabel(value, 12, valueColor, FontKind.MonoBold, HorizontalAlignment.Center));
		parent.AddChild(panel);
	}

	private PanelContainer CreateAbilityBox(string label, string body, Color bg, Color border, Color labelColor, Color bodyColor)
	{
		var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		panel.AddThemeStyleboxOverride("panel", MakePanelBox(bg, border, 1, 2));
		var margin = CreateMargin(8, 8, 6, 7);
		panel.AddChild(margin);
		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 2);
		margin.AddChild(box);
		box.AddChild(MakeLabel(label, 10, labelColor, FontKind.MonoBold));
		var bodyLbl = MakeLabel(body, 12, bodyColor, FontKind.DisplayMedium);
		bodyLbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		box.AddChild(bodyLbl);
		return panel;
	}

	private static TankRole OtherRole(TankRole role) =>
		role == TankRole.Sniper ? TankRole.Tanker : TankRole.Sniper;

	private void RefreshRoleSelection()
	{
		if (_sniperCard == null) return;
		bool coop = !_pendingSingle;
		_swapBtn.Visible = coop;
		_singleBadgePanel.Visible = !coop;

		bool sniperP1 = _pendingP1Role == TankRole.Sniper;
		_swapBtn.Text = coop
			? $"CO-OP: P1 {(sniperP1 ? "SNIPER" : "TANKER")} | P2 {(sniperP1 ? "TANKER" : "SNIPER")}"
			: "";

		ApplyRoleCardState(true, _sniperCard, _sniperTagPanel, _sniperTagLabel, _sniperPickBtn, sniperP1, coop);
		ApplyRoleCardState(false, _tankerCard, _tankerTagPanel, _tankerTagLabel, _tankerPickBtn, !sniperP1, coop);
	}

	private void ApplyRoleCardState(bool isSniper, PanelContainer card, PanelContainer tagPanel, Label tagLabel, Button pickBtn, bool isP1, bool coop)
	{
		Color roleColor = isSniper ? ColCyan : ColAmber;
		string roleName = isSniper ? "SNIPER" : "TANKER";

		if (isP1)
		{
			tagPanel.AddThemeStyleboxOverride("panel", MakeBadgeBox(ColP1Gold, ColP1Gold, false));
			tagLabel.Text = "P1 (WASD)";
			tagLabel.AddThemeColorOverride("font_color", ColOnGold);
		}
		else if (coop)
		{
			tagPanel.AddThemeStyleboxOverride("panel", MakeBadgeBox(ColP2Cyan, ColP2Cyan, false));
			tagLabel.Text = "P2 (ARROWS)";
			tagLabel.AddThemeColorOverride("font_color", ColOnP2Cyan);
		}
		else
		{
			tagPanel.AddThemeStyleboxOverride("panel", MakeBadgeBox(ColSurfaceHigh, ColTrenchBorder, true));
			tagLabel.Text = "DỰ BỊ";
			tagLabel.AddThemeColorOverride("font_color", ColTextMuted);
		}

		card.AddThemeStyleboxOverride("panel", isP1
			? MakePanelBox(ColSurfaceLow, ColGold, 2, 3)
			: MakePanelBox(ColSurfaceLow, roleColor, 2, 3));

		ApplyButtonStyle(pickBtn, isP1 ? BtnKind.Primary : (isSniper ? BtnKind.Sniper : BtnKind.Tanker));
		pickBtn.Text = isP1 ? (coop ? $"P1: {roleName}" : "ĐÃ CHỌN") : $"CHỌN {roleName}";
	}

	private void ShowMenuPage(VBoxContainer target)
	{
		if (target == null) return;
		_currentMenuPage = target;
		_telemetry.Visible = target == _mainMenuPage;
		_menuNoticeLabel.Visible = false;
		VBoxContainer[] pages = { _mainMenuPage, _howToPlayPage, _highScoresPage, _modeSelectPage, _rolePage };
		foreach (var page in pages)
		{
			if (page != null) page.Visible = page == target;
		}
		if (_menuNoticeLabel != null && target != _mainMenuPage)
			_menuNoticeLabel.Text = "";
	}

	private bool HandleMenuBack()
	{
		if (_menuOverlay == null || !_menuOverlay.Visible) return false;
		if (_currentMenuPage == null || _currentMenuPage == _mainMenuPage) return false;
		if (_currentMenuPage == _rolePage) ShowMenuPage(_modeSelectPage);
		else ShowMenuPage(_mainMenuPage);
		return true;
	}

	private void ShowMenuNotice(string msg, Color col)
	{
		if (_menuNoticeLabel != null && _menuOverlay != null && _menuOverlay.Visible)
		{
			_menuNoticeLabel.Text = msg;
			_menuNoticeLabel.Visible = true;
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
			var dto = _slot.Read(previous: Input.IsKeyPressed(Key.Shift));
			GameConfig.PendingLoadSave = dto;
			GetTree().Paused = false;
			GetTree().ReloadCurrentScene();
		}
		catch (Exception ex) when (ex is SaveCorruptedException or System.IO.IOException or UnauthorizedAccessException)
		{
			GD.PushWarning(ex.Message);
			ShowMenuNotice("Không tải được. Giữ Shift khi bấm để thử bản dự phòng.", ColCrimson);
		}
	}

	private void RefreshHighScoresText()
	{
		if (_highScoresBody == null) return;
		try
		{
			var list = _leaderboard.Read();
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
			GD.PushWarning(ex.Message);
			_highScoresBody.Text = "Không đọc được bảng điểm. Kiểm tra Data/highscores.json.";
		}
	}

	// ============================================================
	// PAUSE OVERLAY
	// ============================================================
	private void SetupPauseMenu(Control root)
	{
		_pauseOverlay = new ColorRect
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect,
			Color = new Color(0.02f, 0.027f, 0.05f, 0.78f),
			Visible = false
		};
		root.AddChild(_pauseOverlay);

		var center = new CenterContainer
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect
		};
		_pauseOverlay.AddChild(center);

		var card = new PanelContainer { CustomMinimumSize = new Vector2(524, 0) };
		card.AddThemeStyleboxOverride("panel", MakePanelBox(new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.98f), ColGold, 2, 3));
		center.AddChild(card);

		var margin = CreateMargin(26, 26, 22, 20);
		card.AddChild(margin);

		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 6);
		margin.AddChild(box);

		box.AddChild(MakeLabel("◆ SYSTEM PAUSED ◆", 12, ColGold, FontKind.MonoBold, HorizontalAlignment.Center));
		box.AddChild(MakeLabel("TẠM DỪNG", 32, ColTextMain, FontKind.DisplayBold, HorizontalAlignment.Center));
		box.AddChild(MakeLabel("// TRẬN CHIẾN ĐANG TẠM DỪNG //", 12, ColTextMuted, FontKind.MonoBold, HorizontalAlignment.Center));
		box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6) });

		var resumeBtn = CreateButton("▶  TIẾP TỤC    [ESC / P]", BtnKind.Primary, 15, 44);
		resumeBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		resumeBtn.Pressed += ResumeGame;
		box.AddChild(resumeBtn);

		var grid = new GridContainer { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		grid.AddThemeConstantOverride("h_separation", 9);
		grid.AddThemeConstantOverride("v_separation", 9);
		box.AddChild(grid);

		var saveBtn = CreateButton("LƯU TRẠNG THÁI (SAVE JSON)", BtnKind.Steel, 11, 40);
		saveBtn.CustomMinimumSize = new Vector2(230, 40);
		saveBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		saveBtn.Pressed += SaveCurrentMatch;
		grid.AddChild(saveBtn);

		_muteBtn = CreateButton("ÂM THANH: ĐANG BẬT", BtnKind.Steel, 11, 40);
		_muteBtn.CustomMinimumSize = new Vector2(230, 40);
		_muteBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		_muteBtn.Pressed += () =>
		{
			_audio?.ToggleMute();
			_muteBtn.Text = (_audio != null && _audio.IsMuted) ? "ÂM THANH: ĐANG TẮT" : "ÂM THANH: ĐANG BẬT";
		};
		grid.AddChild(_muteBtn);
		var volume = new HSlider { MinValue = 0, MaxValue = 100, Step = 5, Value = _audio.Volume };
		var volumeText = MakeLabel($"ÂM LƯỢNG  {_audio.Volume}%", 12, ColGold, FontKind.MonoBold);
		volume.ValueChanged += value =>
		{
			_audio.SetVolume(value);
			volumeText.Text = $"ÂM LƯỢNG  {_audio.Volume}%";
		};
		box.AddChild(volumeText);
		box.AddChild(volume);

		var retryBtn = CreateButton("CHƠI LẠI TRẬN NÀY", BtnKind.Steel, 11, 40);
		retryBtn.CustomMinimumSize = new Vector2(230, 40);
		retryBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		retryBtn.Pressed += () =>
		{
			GetTree().Paused = false;
			GetTree().ReloadCurrentScene();
		};
		grid.AddChild(retryBtn);

		var changeBtn = CreateButton("ĐỔI CHẾ ĐỘ", BtnKind.Steel, 11, 40);
		changeBtn.CustomMinimumSize = new Vector2(230, 40);
		changeBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		changeBtn.Pressed += () =>
		{
			GameConfig.ModeSelected = false;
			GetTree().Paused = false;
			GetTree().ReloadCurrentScene();
		};
		grid.AddChild(changeBtn);

		var quitBtn = CreateButton("X  THOÁT GAME", BtnKind.Destructive, 13, 38);
		quitBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		quitBtn.Pressed += () => GetTree().Quit();
		box.AddChild(quitBtn);

		_pauseNoticeLabel = MakeLabel("", 12, ColGreen, FontKind.MonoBold, HorizontalAlignment.Center);
		box.AddChild(_pauseNoticeLabel);
	}

	// ============================================================
	// END SCREEN
	// ============================================================
	private void SetupEndScreen(Control root)
	{
		_endOverlay = new ColorRect
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect,
			Color = new Color(0.02f, 0.027f, 0.05f, 0.74f),
			Visible = false
		};
		root.AddChild(_endOverlay);

		var center = new CenterContainer
		{
			LayoutMode = 1,
			AnchorsPreset = (int)Control.LayoutPreset.FullRect
		};
		_endOverlay.AddChild(center);

		_endCard = new PanelContainer { CustomMinimumSize = new Vector2(512, 0) };
		_endCard.AddThemeStyleboxOverride("panel", MakePanelBox(new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.97f), ColGold, 2, 3));
		center.AddChild(_endCard);

		var margin = CreateMargin(26, 26, 22, 20);
		_endCard.AddChild(margin);

		var box = new VBoxContainer();
		box.AddThemeConstantOverride("separation", 6);
		margin.AddChild(box);

		_endTagLabel = MakeLabel("◆ MISSION DEBRIEFING ◆", 12, ColGold, FontKind.MonoBold, HorizontalAlignment.Center);
		box.AddChild(_endTagLabel);

		_endTitleLabel = MakeLabel("CHIẾN THẮNG!", 44, ColGreen, FontKind.DisplayBold, HorizontalAlignment.Center);
		box.AddChild(_endTitleLabel);

		_endSubLabel = MakeLabel("", 12, ColTextMuted, FontKind.MonoBold, HorizontalAlignment.Center);
		_endSubLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		box.AddChild(_endSubLabel);

		var statsPanel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
		statsPanel.AddThemeStyleboxOverride("panel", MakePanelBox(ColSurfaceLow, ColOutlineVariant, 1, 2));
		var statsMargin = CreateMargin(14, 14, 8, 8);
		statsPanel.AddChild(statsMargin);
		_endStatsLabel = MakeLabel("", 12, ColTextMain, FontKind.MonoBold);
		statsMargin.AddChild(_endStatsLabel);
		box.AddChild(statsPanel);

		_endTipLabel = MakeLabel("", 12, ColTextMuted, FontKind.DisplayMedium, HorizontalAlignment.Center);
		_endTipLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		box.AddChild(_endTipLabel);

		var btnRow = new HBoxContainer();
		btnRow.AddThemeConstantOverride("separation", 10);
		box.AddChild(btnRow);

		_endRetryBtn = CreateButton("[SPACE/ENTER] CHƠI LẠI", BtnKind.Primary, 12, 40);
		_endRetryBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		_endRetryBtn.Pressed += () => GetTree().ReloadCurrentScene();
		btnRow.AddChild(_endRetryBtn);

		_endModeBtn = CreateButton("[M] ĐỔI CHẾ ĐỘ", BtnKind.Steel, 12, 40);
		_endModeBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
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

		if (_bannerTween != null)
		{
			_bannerTween.Kill();
			_bannerTween = null;
		}
		if (_bannerPanel != null) _bannerPanel.Modulate = new Color(1, 1, 1, 0);
		if (_pauseOverlay != null) _pauseOverlay.Visible = false;

		_endOverlay.Visible = true;

		Color accent = victory ? ColGreen : ColCrimson;
		_endCard.AddThemeStyleboxOverride("panel", MakePanelBox(new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.97f), accent, 2, 3));

		_endTagLabel.Text = victory ? "◆ MISSION DEBRIEFING ◆" : "◆ CRITICAL FAILURE // SECTOR 04 ◆";
		_endTagLabel.AddThemeColorOverride("font_color", accent);

		_endTitleLabel.Text = victory ? "CHIẾN THẮNG!" : "GAME OVER // THẤT BẠI";
		_endTitleLabel.AddThemeColorOverride("font_color", victory ? ColGreen : ColCrimson);

		_endSubLabel.Text = subtitle ?? "";

		int mins = Mathf.FloorToInt(_matchElapsed / 60f);
		int secs = Mathf.FloorToInt(_matchElapsed % 60f);
		string baseHp = _base != null ? $"{_base.CurrentHp}/{_base.MaxHp} HP" : "0/10 HP";

		_endStatsLabel.Text =
			$"• ĐIỂM SỐ       : {_score:N0}\n" +
			$"• WAVE ĐẠT ĐƯỢC : {CurrentWave}/{MaxWaves}\n" +
			$"• ĐẠI BÀNG      : {baseHp}\n" +
			$"• ĐỊCH ĐÃ DIỆT   : {_totalKills}\n" +
			$"• BOSS ĐÃ HẠ    : {_bossesDefeated}/2\n" +
			$"• THỜI GIAN     : {mins:00}:{secs:00}";

		_endTipLabel.Text = victory
			? "XUẤT SẮC! Toàn bộ 10 đợt tấn công và Final Boss đã bị tiêu diệt."
			: "MẸO: Nhặt hòm thính CĂN CỨ (Vàng) để hồi +2 HP Đại Bàng & xây lại 8 ô gạch bảo vệ!";
	}

	// ============================================================
	// HUD LOGIC
	// ============================================================
	private void UpdateBossHud(string bossName, int currentHp, int maxHp)
	{
		if (_bossHudBar == null) return;

		string upper = (bossName ?? "BOSS").ToUpperInvariant();
		float ratio = maxHp > 0 ? (float)currentHp / maxHp : 0f;
		string label;
		Color accent;

		if (upper.Contains("REAPER"))
		{
			if (ratio > 0.66f) { label = "EAGLE REAPER • PHASE 1 (360° 10 ĐẠN)"; accent = ColGold; }
			else if (ratio > 0.33f) { label = "EAGLE REAPER • PHASE 2 (CHÙM 3 + GỌI LÍNH)"; accent = ColAmber; }
			else { label = "EAGLE REAPER • PHASE 3 (CUỒNG NỘ ×2.0)"; accent = ColCrimson; }
		}
		else if (upper.Contains("CRAB"))
		{
			label = "IRON CRAB (MINI BOSS)";
			accent = ColCrimson;
		}
		else
		{
			label = upper;
			accent = ColCrimson;
		}

		if (_bossNameLabel != null)
		{
			_bossNameLabel.Text = label;
			_bossNameLabel.AddThemeColorOverride("font_color", ColOnCrimsonContainer);
		}
		if (_bossHpValueLabel != null)
			_bossHpValueLabel.Text = $"{currentHp}/{maxHp} HP";
		if (_bossHpBar != null)
		{
			_bossHpBar.MaxValue = maxHp;
			_bossHpBar.Value = currentHp;
		}
		ApplyBossProgressStyle(accent);
		_bossHudBar.AddThemeStyleboxOverride("panel", MakePanelBox(
			new Color(ColPanelBase.R, ColPanelBase.G, ColPanelBase.B, 0.95f), accent, 2, 2));
		_bossHudBar.Visible = currentHp > 0;
	}

	private void UpdateUI()
	{
		if (_infoLabel == null) return;

		int enemiesLeft = EnemiesRemainingToSpawn + ActiveEnemyCount;
		string baseText = _base != null ? $"{_base.CurrentHp}/{_base.MaxHp}" : "0/10";
		_infoLabel.Text = $"WAVE: {CurrentWave}/{MaxWaves} | QUÁI CÒN: {enemiesLeft} | ĐẠI BÀNG: {baseText} HP | ĐIỂM: {_score:N0}";

		if (_pauseBtn != null)
			_pauseBtn.Visible = State == GameState.WaveActive || State == GameState.Intermission;

		PlayerTank p1 = null, p2 = null;
		foreach (Node node in GetTree().GetNodesInGroup("players"))
		{
			if (node is PlayerTank p)
			{
				if (p.PlayerId == 1) p1 = p;
				else if (p.PlayerId == 2) p2 = p;
			}
		}

		UpdatePlayerHudSlot(_p1Pill, "P1", "E", p1);
		_finalFrame.Visible = CurrentWave == MaxWaves && _bossHudBar.Visible;
		float rowY = _bossHudBar.Visible ? 2f : 17f;
		_topHudBar.Position = new Vector2(_topHudBar.Position.X, rowY);
		_pauseBtn.Position = new Vector2(_pauseBtn.Position.X, rowY);
		var down = p1?.IsDowned == true ? p1 : p2?.IsDowned == true ? p2 : null;
		_rescuePanel.Visible = !GameConfig.IsSinglePlayer && down != null && State == GameState.WaveActive;
		if (_rescuePanel.Visible)
		{
			_rescueTitle.Text = $"P{down.PlayerId} ĐANG GỤC  {down.CurrentDownedTimer:0.0}s";
			_rescueDetail.Text = down.ReviveProgress > 0
				? $"P{3 - down.PlayerId} ĐANG CỨU  {down.ReviveProgress:0.0} / {down.ReviveTimeRequired:0.0}s"
				: $"P{3 - down.PlayerId} ĐẾN GẦN ≤{down.ReviveDistance:0} PX TRONG {down.ReviveTimeRequired:0.0}s";
			_rescueProgress.MaxValue = down.ReviveTimeRequired;
			_rescueProgress.Value = down.ReviveProgress;
		}
		if (!GameConfig.IsSinglePlayer)
		{
			if (_p2HudBox != null) _p2HudBox.Visible = true;
			UpdatePlayerHudSlot(_p2Pill, "P2", "/", p2);
			if (down != null && down.ReviveProgress > 0)
			{
				var helper = down == p1 ? _p2Pill : _p1Pill;
				helper.StatusLabel.Text = $"ĐANG CỨU P{down.PlayerId}";
				helper.StatusLabel.AddThemeColorOverride("font_color", ColGreen);
			}
		}
		else if (_p2HudBox != null)
		{
			_p2HudBox.Visible = false;
		}
	}

	private void UpdatePlayerHudSlot(PlayerPillRefs pill, string name, string skillKey, PlayerTank p)
	{
		if (pill == null) return;

		Color accent = pill.IsP1 ? ColP1Gold : ColP2Cyan;
		Color onAccent = pill.IsP1 ? ColOnGold : ColOnP2Cyan;

		if (p == null)
		{
			pill.NameLabel.Text = $"{name}: N/A";
			pill.HeartsLabel.Text = "";
			pill.HpLabel.Text = "";
			pill.StatusLabel.Text = "";
			pill.RagePanel.Visible = false;
			return;
		}

		pill.RagePanel.Visible = true;
		string role = p.Role == TankRole.Sniper ? "SNIPER" : "TANKER";
		pill.NameLabel.Text = $"{name} [{role}]";

		if (p.CurrentHp > 0)
		{
			pill.HeartsLabel.Text = new string('♥', p.CurrentHp);
			pill.HeartsLabel.AddThemeColorOverride("font_color", ColAmber);
		}
		else
		{
			pill.HeartsLabel.Text = new string('♥', p.MaxHp);
			pill.HeartsLabel.AddThemeColorOverride("font_color", new Color("#6C5C4A"));
		}

		pill.HpLabel.Text = $"{p.CurrentHp}/{p.MaxHp} HP";
		pill.HpLabel.AddThemeColorOverride("font_color", p.IsDowned || p.IsDead ? ColOnCrimsonContainer : ColTextMuted);
		pill.NameLabel.AddThemeColorOverride("font_color", p.IsDowned || p.IsDead ? ColTextMuted : accent);

		if (p.IsDead)
		{
			pill.Panel.AddThemeStyleboxOverride("panel", pill.BoxAlert);
			pill.RagePanel.AddThemeStyleboxOverride("panel", pill.RageAlert);
			pill.RageLabel.Text = "TỬ TRẬN";
			pill.RageLabel.AddThemeColorOverride("font_color", ColOnCrimson);
			pill.StatusLabel.Text = "";
		}
		else if (p.IsDowned)
		{
			pill.Panel.AddThemeStyleboxOverride("panel", pill.BoxAlert);
			pill.RagePanel.AddThemeStyleboxOverride("panel", pill.RageAlert);
			pill.RageLabel.Text = $"CẦU CỨU • {p.CurrentDownedTimer:0.0}s";
			pill.RageLabel.AddThemeColorOverride("font_color", ColOnCrimson);
			if (p.ReviveProgress > 0.01f)
			{
				int pct = Mathf.Clamp(Mathf.RoundToInt(p.ReviveProgress / p.ReviveTimeRequired * 100f), 0, 100);
				pill.StatusLabel.Text = $"HỒI SINH {pct}%";
				pill.StatusLabel.AddThemeColorOverride("font_color", ColGreen);
			}
			else
			{
				pill.StatusLabel.Text = "";
			}
		}
		else
		{
			pill.Panel.AddThemeStyleboxOverride("panel", pill.BoxNormal);
			if (p.IsSkillActive)
			{
				pill.RagePanel.AddThemeStyleboxOverride("panel", pill.RageActive);
				pill.RageLabel.Text = "SKILL ON";
				pill.RageLabel.AddThemeColorOverride("font_color", ColOnGold);
				pill.StatusLabel.Text = $"SKILL ĐANG BẬT! ({p.SkillRemaining:0.0}s)";
				pill.StatusLabel.AddThemeColorOverride("font_color", ColGreen);
			}
			else if (p.IsSkillReady)
			{
				pill.RagePanel.AddThemeStyleboxOverride("panel", pill.RageNormal);
				pill.RageLabel.Text = $"NỘ {p.CurrentRage}%";
				pill.RageLabel.AddThemeColorOverride("font_color", onAccent);
				pill.StatusLabel.Text = $"SKILL SẴN ({skillKey})";
				pill.StatusLabel.AddThemeColorOverride("font_color", ColGold);
			}
			else
			{
				pill.RagePanel.AddThemeStyleboxOverride("panel", pill.RageNormal);
				pill.RageLabel.Text = $"NỘ {p.CurrentRage}%";
				pill.RageLabel.AddThemeColorOverride("font_color", onAccent);
				pill.StatusLabel.Text = "ĐANG NẠP NỘ";
				pill.StatusLabel.AddThemeColorOverride("font_color", ColTextMuted);
			}
		}
		if (!p.IsDead && !p.IsDowned && _rewards.TryGetValue(p.PlayerId, out var notice)
			&& _matchElapsed < notice.until)
		{
			pill.StatusLabel.Text = notice.text;
			pill.StatusLabel.AddThemeColorOverride("font_color", ColGold);
		}
	}

	private readonly System.Collections.Generic.Dictionary<int, (string text, float until)> _rewards = new();

	internal void NotifyPickup(int playerId, SupplyRewardType reward)
	{
		string text = reward switch
		{
			SupplyRewardType.Heal => "HỒI MÁU",
			SupplyRewardType.Rage => "TIẾP NỘ",
			SupplyRewardType.RepairBase => "SỬA CĂN CỨ",
			SupplyRewardType.Overdrive => "TĂNG TỐC 6s",
			_ => ""
		};
		_rewards[playerId] = (text, _matchElapsed + 1.6f);
	}
}
