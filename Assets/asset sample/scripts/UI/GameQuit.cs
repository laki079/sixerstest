using UnityEngine;

// WHAT THIS FILE IS
// One place that closes the game, used by every "게임 종료" button (the map,
// the party select screen and the end screen).
//
// Application.Quit closes a BUILT game (the .exe). Inside the Unity Editor it
// does nothing, so there we stop Play mode instead, which feels the same
// while testing.
public static class GameQuit
{
	public static void Quit()
	{
		// "#if UNITY_EDITOR" = this part only exists inside the Editor. It is
		// left out of the built game, where UnityEditor doesn't exist.
#if UNITY_EDITOR
		UnityEditor.EditorApplication.isPlaying = false;
#else
		Application.Quit();
#endif
	}
}
