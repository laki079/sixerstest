using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// Makes a Button open and close a panel: click once to show it, again to
// hide it. Used for the battle log, which is hidden until "로그" is clicked.
//
// SETUP IN THE EDITOR
//   - Add THIS component to a Button (GameObject > UI > Legacy > Button).
//   - Drag the panel to open/close (e.g. BattleLogpanel) into Panel.
//   - Optional: drag the button's Text into Label to swap its words.
// The panel can be visible or hidden in the scene: Start Open decides.
public class PanelToggle : MonoBehaviour
{
	public GameObject panel;

	// Is the panel open when the scene starts?
	public bool startOpen = false;

	// Ticked: the 설정 option "전투 로그 열기" decides instead of Start Open
	// (see GameSettings). Untick it for any panel that isn't the battle log.
	public bool useLogOption = true;

	// Optional: the button's own Text, and the words it shows.
	public Text label;
	public string openText = "로그";    // shown while the panel is CLOSED (click to open)
	public string closeText = "닫기";   // shown while the panel is OPEN (click to close)

	void Awake()
	{
		// "this.GetComponent<Button>()" finds the Button on the same object.
		Button button = GetComponent<Button>();
		if (button != null)
			button.onClick.AddListener(Toggle);

		SetOpen(useLogOption ? GameSettings.BattleLogOpen : startOpen);
	}

	public void Toggle()
	{
		if (panel != null)
			SetOpen(!panel.activeSelf);
	}

	void SetOpen(bool open)
	{
		if (panel != null)
			panel.SetActive(open);

		if (label != null)
			label.text = open ? closeText : openText;
	}
}
