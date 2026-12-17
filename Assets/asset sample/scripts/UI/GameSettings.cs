using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// WHAT THIS FILE IS
// The player's OPTIONS (the 설정 scene changes them, see OptionsScreen):
// screen mode, resolution, VSync, frame limit, FPS counter, volumes, card
// size, screen shake, battle log, battle speed, message time and
// skipping battle animations. They are kept in PlayerPrefs, Unity's small
// built-in store for settings (on Windows it lives in the registry), so they
// are remembered after the game is closed. This is separate from the run's
// save file (SaveSystem): deleting the save never touches the options.
//
// Every option is read straight from PlayerPrefs each time, so nothing here
// is a static value that could survive between Play sessions in the Editor.
// The options are applied automatically when the game starts (ApplyOnStart).
//
// NOTE: in the Editor, resolution and screen mode do nothing (the Game view
// decides its own size). Test those in a build.
// =====================================================================
public static class GameSettings
{
	// The names the values are stored under in PlayerPrefs.
	const string FullscreenKey = "opt_fullscreen";
	const string ResolutionKey = "opt_resolution";
	const string VSyncKey = "opt_vsync";
	const string FpsKey = "opt_fps";
	const string MasterKey = "opt_master_volume";
	const string MusicKey = "opt_music_volume";
	const string SfxKey = "opt_sfx_volume";
	const string SpeedKey = "opt_battle_speed";
	const string SkipAnimKey = "opt_skip_animations";
	const string ShowFpsKey = "opt_show_fps";
	const string CardSizeKey = "opt_card_size";
	const string ShakeKey = "opt_screen_shake";
	const string LogOpenKey = "opt_log_open";
	const string MessageTimeKey = "opt_message_time";
	const string DevWinKey = "dev_win_button";
	const string DevSkipKey = "dev_skip_button";
	const string DevRefillKey = "dev_refill_button";
	const string ShieldDecayKey = "dev_shield_decay";
	const string EnemyIntentKey = "dev_enemy_intent";

	// Every key above, for ResetToDefaults.
	static readonly string[] allKeys =
	{
		FullscreenKey, ResolutionKey, VSyncKey, FpsKey, MasterKey, MusicKey, SfxKey,
		SpeedKey, SkipAnimKey, ShowFpsKey, CardSizeKey, ShakeKey, LogOpenKey, MessageTimeKey,
	};

	// ---------- THE CHOICES ----------

	// Frame limits. -1 = no limit (무제한).
	public static readonly int[] FpsChoices = { 30, 60, 120, 144, -1 };

	// Battle speeds (x1 = normal).
	public static readonly float[] SpeedChoices = { 1f, 1.5f, 2f, 3f };

	// Card sizes in battle: multiplied into HandDisplay's Hand Scale.
	public static readonly float[] CardSizeChoices = { 0.85f, 1f, 1.15f };
	public static readonly string[] CardSizeNames = { "작게", "보통", "크게" };

	// How long each battle message stays before the next one (x the normal time).
	public static readonly float[] MessageTimeChoices = { 0.5f, 1f, 1.5f };
	public static readonly string[] MessageTimeNames = { "짧게", "보통", "길게" };

	// 16:9 resolutions (the game is made for 16:9). Only the ones that fit the
	// player's screen are offered (see AvailableResolutions).
	static readonly Vector2Int[] allResolutions =
	{
		new Vector2Int(1280, 720),
		new Vector2Int(1600, 900),
		new Vector2Int(1920, 1080),
		new Vector2Int(2560, 1440),
		new Vector2Int(3840, 2160),
	};

	// The resolutions that fit this monitor (always at least the smallest).
	public static List<Vector2Int> AvailableResolutions()
	{
		// Display.main.systemWidth = the monitor's own width in pixels.
		int maxWidth = Display.main.systemWidth;
		int maxHeight = Display.main.systemHeight;

		List<Vector2Int> list = new List<Vector2Int>();
		foreach (Vector2Int r in allResolutions)
		{
			if (r.x <= maxWidth && r.y <= maxHeight)
				list.Add(r);
		}

		if (list.Count == 0)
			list.Add(allResolutions[0]);
		return list;
	}

	// ---------- THE OPTIONS ----------
	// "get" reads the stored value (or the default if there is none yet);
	// "set" stores it and puts it into effect at once.

	// 전체 화면 (true) or 창 모드 (false). Default: full screen.
	public static bool Fullscreen
	{
		get { return PlayerPrefs.GetInt(FullscreenKey, 1) == 1; }
		set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); Store(); ApplyScreen(); }
	}

	// Position in AvailableResolutions(). Default: the biggest that fits.
	public static int ResolutionIndex
	{
		get
		{
			int count = AvailableResolutions().Count;
			return Mathf.Clamp(PlayerPrefs.GetInt(ResolutionKey, count - 1), 0, count - 1);
		}
		set { PlayerPrefs.SetInt(ResolutionKey, value); Store(); ApplyScreen(); }
	}

	// 수직 동기화: matches the frame rate to the monitor. While it is on, the
	// frame limit is ignored (Unity's rule). Default: on.
	public static bool VSync
	{
		get { return PlayerPrefs.GetInt(VSyncKey, 1) == 1; }
		set { PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0); Store(); ApplyFrameRate(); }
	}

	// Position in FpsChoices. Default: 60.
	public static int FpsIndex
	{
		get { return Mathf.Clamp(PlayerPrefs.GetInt(FpsKey, 1), 0, FpsChoices.Length - 1); }
		set { PlayerPrefs.SetInt(FpsKey, value); Store(); ApplyFrameRate(); }
	}

	// FPS 표시: a small frame counter in the top-left corner (see FpsCounter).
	public static bool ShowFps
	{
		get { return PlayerPrefs.GetInt(ShowFpsKey, 0) == 1; }
		set { PlayerPrefs.SetInt(ShowFpsKey, value ? 1 : 0); Store(); }
	}

	// Volumes from 0 (silent) to 1 (full). Default: full.
	// Master works now (it turns ALL sound up or down). There is no music or
	// sound effect yet: when there is, their AudioSources should multiply their
	// volume by MusicVolume or SfxVolume.
	// (No Store() here: a slider sets these many times while it is dragged, so
	// the Options screen stores them once when it closes.)
	public static float MasterVolume
	{
		get { return PlayerPrefs.GetFloat(MasterKey, 1f); }
		set { PlayerPrefs.SetFloat(MasterKey, Mathf.Clamp01(value)); ApplyVolume(); }
	}

	public static float MusicVolume
	{
		get { return PlayerPrefs.GetFloat(MusicKey, 1f); }
		set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); }
	}

	public static float SfxVolume
	{
		get { return PlayerPrefs.GetFloat(SfxKey, 1f); }
		set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); }
	}

	// 카드 크기: position in CardSizeChoices. Default: 보통.
	public static int CardSizeIndex
	{
		get { return Mathf.Clamp(PlayerPrefs.GetInt(CardSizeKey, 1), 0, CardSizeChoices.Length - 1); }
		set { PlayerPrefs.SetInt(CardSizeKey, value); Store(); }
	}

	public static float CardSize => CardSizeChoices[CardSizeIndex];

	// 화면 흔들림: units shaking when hit or clashing. Default: on.
	public static bool ScreenShake
	{
		get { return PlayerPrefs.GetInt(ShakeKey, 1) == 1; }
		set { PlayerPrefs.SetInt(ShakeKey, value ? 1 : 0); Store(); }
	}

	// 전투 로그 열기: the battle log starts open. Default: closed.
	public static bool BattleLogOpen
	{
		get { return PlayerPrefs.GetInt(LogOpenKey, 0) == 1; }
		set { PlayerPrefs.SetInt(LogOpenKey, value ? 1 : 0); Store(); }
	}

	// 메시지 대기 시간: position in MessageTimeChoices. Default: 보통.
	public static int MessageTimeIndex
	{
		get { return Mathf.Clamp(PlayerPrefs.GetInt(MessageTimeKey, 1), 0, MessageTimeChoices.Length - 1); }
		set { PlayerPrefs.SetInt(MessageTimeKey, value); Store(); }
	}

	public static float MessageTime => MessageTimeChoices[MessageTimeIndex];

	// DEV ONLY (remove with those buttons): which "[개발]" buttons show in battle,
	// set in the developer options (see DevOptionsScreen), NOT in 설정. A button
	// also needs its tick box on Battle System. Default: all on.
	public static bool DevWinButton
	{
		get { return PlayerPrefs.GetInt(DevWinKey, 1) == 1; }
		set { PlayerPrefs.SetInt(DevWinKey, value ? 1 : 0); Store(); }
	}

	public static bool DevSkipButton
	{
		get { return PlayerPrefs.GetInt(DevSkipKey, 1) == 1; }
		set { PlayerPrefs.SetInt(DevSkipKey, value ? 1 : 0); Store(); }
	}

	public static bool DevRefillButton
	{
		get { return PlayerPrefs.GetInt(DevRefillKey, 1) == 1; }
		set { PlayerPrefs.SetInt(DevRefillKey, value ? 1 : 0); Store(); }
	}

	// Balance setting, set in the developer options (NOT in 설정): how much of
	// every shield is lost at the end of each round, in percent. 0 = shields
	// never shrink, 100 = they vanish every round. Default 50.
	public static int ShieldDecayPercent
	{
		get { return Mathf.Clamp(PlayerPrefs.GetInt(ShieldDecayKey, 50), 0, 100); }
		set { PlayerPrefs.SetInt(ShieldDecayKey, Mathf.Clamp(value, 0, 100)); Store(); }
	}

	// Set in the developer options: show every enemy's card and target at the
	// start of each round. (Enemies always choose at the start of the round,
	// before the party; this only decides if the player sees it.) Default on.
	public static bool ShowEnemyIntent
	{
		get { return PlayerPrefs.GetInt(EnemyIntentKey, 1) == 1; }
		set { PlayerPrefs.SetInt(EnemyIntentKey, value ? 1 : 0); Store(); }
	}

	// Position in SpeedChoices. Default: x1. BattleSystem uses BattleSpeed.
	public static int BattleSpeedIndex
	{
		get { return Mathf.Clamp(PlayerPrefs.GetInt(SpeedKey, 0), 0, SpeedChoices.Length - 1); }
		set { PlayerPrefs.SetInt(SpeedKey, value); Store(); }
	}

	public static float BattleSpeed => SpeedChoices[BattleSpeedIndex];

	// 애니메이션 건너뛰기: attacks, heals, shields and clashes happen at once,
	// without their animation (falling and getting back up still play).
	public static bool SkipAnimations
	{
		get { return PlayerPrefs.GetInt(SkipAnimKey, 0) == 1; }
		set { PlayerPrefs.SetInt(SkipAnimKey, value ? 1 : 0); Store(); }
	}

	// ---------- APPLYING ----------

	// Runs once when the game starts (after the first scene is loaded).
	// The screen is only changed if the player has chosen something before,
	// so the very first start uses the Player Settings.
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	static void ApplyOnStart()
	{
		Time.timeScale = 1f; // in case a battle was stopped halfway (Editor)
		ApplyFrameRate();
		ApplyVolume();

		if (PlayerPrefs.HasKey(FullscreenKey) || PlayerPrefs.HasKey(ResolutionKey))
			ApplyScreen();

		FpsCounter.Create(); // shows itself only while FPS 표시 is on
	}

	static void ApplyScreen()
	{
		Vector2Int r = AvailableResolutions()[ResolutionIndex];
		// FullScreenWindow = borderless full screen (switches quickly and safely).
		Screen.SetResolution(r.x, r.y, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
	}

	static void ApplyFrameRate()
	{
		QualitySettings.vSyncCount = VSync ? 1 : 0;
		Application.targetFrameRate = FpsChoices[FpsIndex];
	}

	static void ApplyVolume()
	{
		// AudioListener.volume = the volume of EVERYTHING the game plays.
		AudioListener.volume = MasterVolume;
	}

	// Writes PlayerPrefs to disk now (normally Unity only does it on quit).
	public static void Store()
	{
		PlayerPrefs.Save();
	}

	// 기본값으로: forgets every option and applies the defaults (full screen
	// at the biggest resolution that fits, VSync on, 60 FPS, full volume, x1...).
	public static void ResetToDefaults()
	{
		foreach (string key in allKeys)
			PlayerPrefs.DeleteKey(key);

		Store();
		ApplyFrameRate();
		ApplyVolume();
		ApplyScreen();
	}
}
