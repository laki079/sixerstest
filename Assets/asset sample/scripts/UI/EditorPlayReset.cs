using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// WHAT THIS FILE IS
// EDITOR ONLY. Every time you press Play in the Unity Editor, this wipes the
// game back to a fresh install:
//   - every setting (GameSettings, incl. the developer options) is deleted,
//     so the defaults come back;
//   - the save file (SaveSystem) is deleted, so 이어하기 is gone.
// It never runs in a built game.
//
// To keep your settings and save between Play sessions (for example to test
// 이어하기), switch it off in the Unity menu bar: Tools > 플레이 시 초기화.
// The tick next to the menu item shows whether it is on. It starts ON.
//
// "#if UNITY_EDITOR ... #endif" = code that only exists inside the Editor.
// When Unity builds the game, everything between them is left out, so the
// build never needs the UnityEditor namespace (which a build doesn't have).
public static class EditorPlayReset
{
#if UNITY_EDITOR
	// EditorPrefs are like PlayerPrefs, but belong to the Editor on this
	// computer (not to the game), so this switch is not wiped by the reset.
	const string EnabledKey = "sixers_reset_on_play";
	const string MenuPath = "Tools/플레이 시 초기화";

	static bool Enabled
	{
		get { return EditorPrefs.GetBool(EnabledKey, true); }
		set { EditorPrefs.SetBool(EnabledKey, value); }
	}

	// SubsystemRegistration = the very first moment of Play, before any scene
	// loads and before GameSettings applies the settings (AfterSceneLoad).
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	static void ResetOnPlay()
	{
		if (!Enabled)
			return;

		// Every PlayerPrefs key of this game: all settings back to default.
		PlayerPrefs.DeleteAll();
		PlayerPrefs.Save();

		// The run save file.
		SaveSystem.Delete();

		Debug.Log("EditorPlayReset: 설정과 저장 파일을 초기화했습니다. (끄기: Tools > 플레이 시 초기화)");
	}

	// [MenuItem] adds an entry to the Unity menu bar. Clicking it flips the switch.
	[MenuItem(MenuPath)]
	static void Toggle()
	{
		Enabled = !Enabled;
		Debug.Log("EditorPlayReset: 플레이 시 초기화 " + (Enabled ? "켜짐" : "꺼짐"));
	}

	// A second method with "true" at the end runs before the menu is shown:
	// here it draws the tick next to the item. Returning true = clickable.
	[MenuItem(MenuPath, true)]
	static bool ToggleCheck()
	{
		Menu.SetChecked(MenuPath, Enabled);
		return true;
	}
#endif
}
