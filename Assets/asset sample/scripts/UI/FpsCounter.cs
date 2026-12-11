using UnityEngine;

// =====================================================================
// WHAT THIS FILE IS
// The FPS counter (frames per second) in the top-left corner, shown while the
// 설정 option "FPS 표시" is on. GameSettings makes ONE of these when the game
// starts; it is kept across every scene (DontDestroyOnLoad), so nothing has
// to be set up in the Editor.
//
// It draws with OnGUI, Unity's old, simple way of drawing on screen from code.
// It only shows digits, so Unity's built-in font is fine here.
// =====================================================================
public class FpsCounter : MonoBehaviour
{
	private float shownFps;        // the number on screen
	private int frames;            // frames counted since the last update
	private float timer;           // seconds since the last update
	private bool show;             // the option, re-read twice a second
	private GUIStyle style;

	// Makes the counter, unless there already is one.
	public static void Create()
	{
		if (FindAnyObjectByType<FpsCounter>() != null)
			return;

		GameObject counter = new GameObject("FpsCounter");
		counter.AddComponent<FpsCounter>();

		// Keeps this object alive when a new scene loads.
		DontDestroyOnLoad(counter);
	}

	void Update()
	{
		// unscaledDeltaTime ignores Time.timeScale, so battle speed (x2, x3)
		// doesn't make the number wrong.
		frames++;
		timer += Time.unscaledDeltaTime;

		// Twice a second: work out the average and re-read the option.
		if (timer >= 0.5f)
		{
			shownFps = frames / timer;
			frames = 0;
			timer = 0f;
			show = GameSettings.ShowFps;
		}
	}

	// OnGUI runs every time Unity draws the old-style GUI.
	void OnGUI()
	{
		if (!show)
			return;

		if (style == null)
		{
			style = new GUIStyle(GUI.skin.label);
			style.fontSize = Mathf.Max(14, Screen.height / 45);
			style.normal.textColor = Color.yellow;
		}

		GUI.Label(new Rect(10f, 6f, 200f, 40f), Mathf.RoundToInt(shownFps) + " FPS", style);
	}
}
