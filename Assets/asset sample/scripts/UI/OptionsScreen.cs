using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// WHAT THIS FILE IS
// The OPTIONS screen (설정), in its own scene (OptionsScene), opened by 설정 on
// the main menu. Three columns of options. Most are a row with the option's
// name, a "<" button, the current value and a ">" button; the volumes are a
// SLIDER (drag it). Every change is put into effect AT ONCE (see GameSettings).
//   화면: 화면 모드, 해상도, 수직 동기화, 프레임 제한, FPS 표시
//   소리: 전체 음량, 배경음, 효과음      표시: 카드 크기, 화면 흔들림, 전투 로그 열기
//   전투: 전투 속도, 애니메이션 건너뛰기, 메시지 대기 시간
// (The developer-only options are in their own screen, see DevOptionsScreen.)
// At the bottom: 기본값으로 (all options back to default), 저장 데이터 삭제
// (deletes the run's save file, after a 예/아니요 box) and 뒤로 (the menu).
//
// SETUP IN THE EDITOR
//   - Make a new scene "OptionsScene" with a Canvas (GameObject > UI > Canvas;
//     Canvas Scaler: Scale With Screen Size, 1920 x 1080). Unity adds an
//     EventSystem too.
//   - Add THIS component to the Canvas object and drag in your Korean font.
//   - Add the scene to File > Build Profiles > Scene List.
// The whole screen is built by code, and built again after every < or >
// click. (Dragging a slider does NOT rebuild, or the slider being dragged
// would be thrown away.)
// =====================================================================
public class OptionsScreen : MonoBehaviour
{
	public Font font;

	// The main menu scene, opened by 뒤로.
	public string menuSceneName = "MainMenu";

	[Header("Text")]
	public string titleText = "설정";
	public string screenHeader = "화면";
	public string soundHeader = "소리";
	public string displayHeader = "표시";
	public string battleHeader = "전투";
	public string backText = "뒤로";
	public string resetText = "기본값으로";
	public string deleteSaveText = "저장 데이터 삭제";
	public string confirmDeleteText = "진행 중인 모험의 저장 데이터를 삭제할까요?\n되돌릴 수 없습니다.";
	public string deletedText = "저장 데이터를 삭제했습니다";
	public string noSaveText = "저장 데이터가 없습니다";
	public string resetDoneText = "모든 설정을 기본값으로 되돌렸습니다";
	public string editorScreenNote = "(화면 모드와 해상도는 빌드에서만 바뀝니다)";
	public string yesText = "예";
	public string noText = "아니요";

	[Header("Look")]
	public int fontSize = 28;
	public float rowHeight = 72f;
	public float columnWidth = 560f;
	public float columnGap = 60f;
	public Color backgroundColor = new Color(0.1f, 0.12f, 0.16f, 1f);
	public Color headerColor = new Color(1f, 0.85f, 0.4f);
	public Color textColor = new Color(0.92f, 0.92f, 0.95f);
	public Color buttonColor = new Color(0.85f, 0.85f, 0.9f);
	public Color dangerColor = new Color(0.95f, 0.55f, 0.5f);
	public Color disabledColor = new Color(0.45f, 0.45f, 0.5f);
	public Color buttonTextColor = new Color(0.12f, 0.1f, 0.08f);
	public Color sliderBackColor = new Color(0.3f, 0.32f, 0.38f);
	public Color sliderFillColor = new Color(1f, 0.85f, 0.4f);

	// ---------- PRIVATE ----------
	private Font activeFont;
	private RectTransform canvasRect;
	private GameObject screenRoot;  // everything we built, so Rebuild can redo it
	private GameObject confirmBox;  // the 저장 데이터 삭제 box, while it is open
	private string message = "";    // the line above the bottom buttons
	private float colW;             // the column width in use (see Rebuild)

	void Start()
	{
		activeFont = UIBuilder.FontOrDefault(font);
		canvasRect = UIBuilder.FindCanvasRoot(this);

		if (canvasRect == null)
		{
			Debug.LogError("OptionsScreen: no Canvas found. Add one (GameObject > UI > Canvas).");
			return;
		}

		if (font == null)
			Debug.LogWarning("OptionsScreen: no Font assigned. Unity's built-in font has no Korean letters, so the text will be blank.");

		Rebuild();
	}

	// Leaving the screen: write the options to disk (the volume sliders don't
	// do it themselves while they are dragged).
	void OnDestroy()
	{
		GameSettings.Store();
	}

	// ---------- BUILDING THE SCREEN ----------

	void Rebuild()
	{
		if (screenRoot != null)
			Destroy(screenRoot);

		Image background = UIBuilder.CreateImage(canvasRect, "Options", backgroundColor);
		UIBuilder.Fill(background.rectTransform);
		screenRoot = background.gameObject;
		RectTransform root = background.rectTransform;

		Text title = UIBuilder.CreateText(root, "Title", titleText, activeFont, fontSize + 34);
		title.color = headerColor;
		UIBuilder.PlaceAt(title.rectTransform, new Vector2(0f, 450f), new Vector2(1600f, 110f));

		// The column width actually used: Column Width, but never so wide that the
		// three columns (plus gaps and a 40 px edge) stick out of the screen.
		float fitWidth = (canvasRect.rect.width - 80f - 2f * columnGap) / 3f;
		colW = Mathf.Min(columnWidth, fitWidth);

		float step = colW + columnGap;
		float top = 330f;

		// ---- LEFT COLUMN: the screen ----
		float x = -step;
		float y = top;

		AddHeader(root, screenHeader, x, y);
		y -= rowHeight;

		AddRow(root, "화면 모드", GameSettings.Fullscreen ? "전체 화면" : "창 모드", x, y, true,
			change => GameSettings.Fullscreen = !GameSettings.Fullscreen);
		y -= rowHeight;

		var resolutions = GameSettings.AvailableResolutions();
		Vector2Int res = resolutions[GameSettings.ResolutionIndex];
		AddRow(root, "해상도", res.x + " x " + res.y, x, y, true,
			change => GameSettings.ResolutionIndex = Wrap(GameSettings.ResolutionIndex + change, resolutions.Count));
		y -= rowHeight;

		AddRow(root, "수직 동기화", OnOff(GameSettings.VSync), x, y, true,
			change => GameSettings.VSync = !GameSettings.VSync);
		y -= rowHeight;

		// While VSync is on the frame limit does nothing, so it is greyed out.
		int fps = GameSettings.FpsChoices[GameSettings.FpsIndex];
		string fpsLabel = GameSettings.VSync ? "동기화 중" : (fps < 0 ? "무제한" : fps + " FPS");
		AddRow(root, "프레임 제한", fpsLabel, x, y, !GameSettings.VSync,
			change => GameSettings.FpsIndex = Wrap(GameSettings.FpsIndex + change, GameSettings.FpsChoices.Length));
		y -= rowHeight;

		AddRow(root, "FPS 표시", OnOff(GameSettings.ShowFps), x, y, true,
			change => GameSettings.ShowFps = !GameSettings.ShowFps);
		y -= rowHeight;

		// "Application.isEditor" = true while running inside the Unity Editor.
		if (Application.isEditor)
		{
			Text note = UIBuilder.CreateText(root, "EditorNote", editorScreenNote, activeFont, fontSize - 8);
			note.color = disabledColor;
			UIBuilder.PlaceAt(note.rectTransform, new Vector2(x, y + 10f), new Vector2(colW, 50f));
		}

		// ---- MIDDLE COLUMN: sound, then display ----
		x = 0f;
		y = top;

		AddHeader(root, soundHeader, x, y);
		y -= rowHeight;

		// "v => ..." runs every time the slider moves, with its new value.
		AddSlider(root, "전체 음량", GameSettings.MasterVolume, x, y, v => GameSettings.MasterVolume = v);
		y -= rowHeight;
		AddSlider(root, "배경음", GameSettings.MusicVolume, x, y, v => GameSettings.MusicVolume = v);
		y -= rowHeight;
		AddSlider(root, "효과음", GameSettings.SfxVolume, x, y, v => GameSettings.SfxVolume = v);
		y -= rowHeight;

		AddHeader(root, displayHeader, x, y);
		y -= rowHeight;

		AddRow(root, "카드 크기", GameSettings.CardSizeNames[GameSettings.CardSizeIndex], x, y, true,
			change => GameSettings.CardSizeIndex = Wrap(GameSettings.CardSizeIndex + change, GameSettings.CardSizeChoices.Length));
		y -= rowHeight;

		AddRow(root, "화면 흔들림", OnOff(GameSettings.ScreenShake), x, y, true,
			change => GameSettings.ScreenShake = !GameSettings.ScreenShake);
		y -= rowHeight;

		AddRow(root, "전투 로그 열기", OnOff(GameSettings.BattleLogOpen), x, y, true,
			change => GameSettings.BattleLogOpen = !GameSettings.BattleLogOpen);

		// ---- RIGHT COLUMN: battle ----
		x = step;
		y = top;

		AddHeader(root, battleHeader, x, y);
		y -= rowHeight;

		AddRow(root, "전투 속도", "x" + GameSettings.BattleSpeed, x, y, true,
			change => GameSettings.BattleSpeedIndex = Wrap(GameSettings.BattleSpeedIndex + change, GameSettings.SpeedChoices.Length));
		y -= rowHeight;

		AddRow(root, "애니메이션 건너뛰기", OnOff(GameSettings.SkipAnimations), x, y, true,
			change => GameSettings.SkipAnimations = !GameSettings.SkipAnimations);
		y -= rowHeight;

		AddRow(root, "메시지 대기 시간", GameSettings.MessageTimeNames[GameSettings.MessageTimeIndex], x, y, true,
			change => GameSettings.MessageTimeIndex = Wrap(GameSettings.MessageTimeIndex + change, GameSettings.MessageTimeChoices.Length));

		// ---- BOTTOM: the message line, then the buttons ----
		Text messageLine = UIBuilder.CreateText(root, "Message", message, activeFont, fontSize);
		messageLine.color = headerColor;
		UIBuilder.PlaceAt(messageLine.rectTransform, new Vector2(0f, -340f), new Vector2(1600f, 60f));

		CreateButton(root, resetText, buttonColor, new Vector2(-420f, -435f), new Vector2(340f, 90f), ResetOptions);
		CreateButton(root, deleteSaveText, SaveSystem.HasSave() ? dangerColor : disabledColor,
			new Vector2(0f, -435f), new Vector2(340f, 90f), AskDeleteSave);
		CreateButton(root, backText, buttonColor, new Vector2(420f, -435f), new Vector2(340f, 90f),
			() => SceneManager.LoadScene(menuSceneName));
	}

	// A yellow section name, like "화면".
	void AddHeader(RectTransform parent, string text, float x, float y)
	{
		Text header = UIBuilder.CreateText(parent, "Header " + text, text, activeFont, fontSize + 8);
		header.color = headerColor;
		header.alignment = TextAnchor.MiddleLeft;
		UIBuilder.PlaceAt(header.rectTransform, new Vector2(x, y), new Vector2(colW, rowHeight));
	}

	// The option's name, in the left half of the column.
	void AddLabel(RectTransform parent, string label, float x, float y)
	{
		Text name = UIBuilder.CreateText(parent, "Option " + label, label, activeFont, fontSize);
		name.color = textColor;
		name.alignment = TextAnchor.MiddleLeft;
		FitText(name);
		UIBuilder.PlaceAt(name.rectTransform, new Vector2(x - colW / 4f, y),
			new Vector2(colW / 2f, rowHeight));
	}

	// One option row: name on the left; "<", value, ">" on the right.
	//   usable = false: the arrows are grey and do nothing
	//   change = what to do on a click; it gets -1 for "<" and +1 for ">"
	void AddRow(RectTransform parent, string label, string value, float x, float y, bool usable,
		System.Action<int> change)
	{
		AddLabel(parent, label, x, y);

		// The value part sits in the right half of the column.
		float valueX = x + colW / 4f;
		float half = colW / 4f - 30f;     // from the value's centre to an arrow's centre
		Vector2 arrowSize = new Vector2(56f, 56f);

		CreateButton(parent, "<", usable ? buttonColor : disabledColor, new Vector2(valueX - half, y), arrowSize,
			() => { if (usable) { change(-1); message = ""; Rebuild(); } });

		Text valueText = UIBuilder.CreateText(parent, "Value " + label, value, activeFont, fontSize - 2);
		valueText.color = usable ? textColor : disabledColor;
		FitText(valueText);
		UIBuilder.PlaceAt(valueText.rectTransform, new Vector2(valueX, y), new Vector2(half * 2f - 66f, rowHeight));

		CreateButton(parent, ">", usable ? buttonColor : disabledColor, new Vector2(valueX + half, y), arrowSize,
			() => { if (usable) { change(1); message = ""; Rebuild(); } });
	}

	// A volume row: name on the left; a slider (0% - 100%) and the percent on
	// the right. Built by code from the same pieces Unity's own UI > Slider
	// uses: a background bar, a "fill" bar and a handle to drag.
	void AddSlider(RectTransform parent, string label, float value, float x, float y,
		System.Action<float> onChange)
	{
		AddLabel(parent, label, x, y);

		float areaLeft = x;                       // the right half of the column
		float areaWidth = colW / 2f;
		float percentWidth = 80f;
		float sliderWidth = areaWidth - percentWidth - 20f;

		// The slider object itself.
		GameObject sliderObject = new GameObject("Slider " + label, typeof(RectTransform));
		sliderObject.transform.SetParent(parent, false);
		RectTransform sliderRect = (RectTransform)sliderObject.transform;
		UIBuilder.PlaceAt(sliderRect, new Vector2(areaLeft + sliderWidth / 2f + 10f, y), new Vector2(sliderWidth, 30f));
		Slider slider = sliderObject.AddComponent<Slider>();

		// The dark bar behind it (a thinner strip in the middle).
		Image back = UIBuilder.CreateImage(sliderRect, "Background", sliderBackColor);
		UIBuilder.SetAnchors(back.rectTransform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Vector2.zero, Vector2.zero);

		// The colored part, from the left end to the handle. The slider moves
		// the Fill's right edge; the Fill Area keeps it inside the bar.
		Image fillAreaImage = UIBuilder.CreateImage(sliderRect, "Fill Area", Color.clear);
		fillAreaImage.raycastTarget = false;
		UIBuilder.SetAnchors(fillAreaImage.rectTransform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f),
			new Vector2(0f, 0f), new Vector2(-10f, 0f));
		Image fill = UIBuilder.CreateImage(fillAreaImage.rectTransform, "Fill", sliderFillColor);
		fill.raycastTarget = false;
		fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

		// The handle you drag. The Handle Area is a bit narrower than the bar so
		// the handle never sticks out at the ends.
		Image handleAreaImage = UIBuilder.CreateImage(sliderRect, "Handle Area", Color.clear);
		handleAreaImage.raycastTarget = false;
		UIBuilder.Stretch(handleAreaImage.rectTransform, new Vector2(12f, 0f), new Vector2(-12f, 0f));
		Image handle = UIBuilder.CreateImage(handleAreaImage.rectTransform, "Handle", buttonColor);
		handle.rectTransform.sizeDelta = new Vector2(24f, 0f);

		slider.fillRect = fill.rectTransform;
		slider.handleRect = handle.rectTransform;
		slider.targetGraphic = handle;       // the handle changes color on hover/press
		slider.direction = Slider.Direction.LeftToRight;
		slider.minValue = 0f;
		slider.maxValue = 1f;
		slider.value = value;

		// The percent on the far right, like "70%".
		Text percent = UIBuilder.CreateText(parent, "Percent " + label, Percent(value), activeFont, fontSize - 2);
		percent.color = textColor;
		UIBuilder.PlaceAt(percent.rectTransform, new Vector2(areaLeft + areaWidth - percentWidth / 2f, y),
			new Vector2(percentWidth, rowHeight));

		// onValueChanged = runs every time the value changes (while dragging too).
		// The value is rounded to whole percents, and only this row is updated.
		slider.onValueChanged.AddListener(v =>
		{
			float rounded = Mathf.Round(v * 100f) / 100f;
			onChange(rounded);
			percent.text = Percent(rounded);
		});
	}

	// A button with a label, its centre "position" pixels from the middle of its parent.
	void CreateButton(RectTransform parent, string label, Color color, Vector2 position, Vector2 size,
		System.Action onClick)
	{
		Button button = UIBuilder.CreateButton(parent, "Button " + label, color, onClick);
		UIBuilder.PlaceAt((RectTransform)button.transform, position, size);

		Text text = UIBuilder.CreateText(button.transform, "Label", label, activeFont, fontSize);
		UIBuilder.Fill(text.rectTransform);
		text.color = buttonTextColor;
	}

	// ---------- SMALL HELPERS ----------

	// Lets a Text shrink its letters (down to 16) if it doesn't fit its box.
	static void FitText(Text text)
	{
		text.resizeTextForBestFit = true;
		text.resizeTextMinSize = 16;
		text.resizeTextMaxSize = text.fontSize;
	}

	// Keeps "index" inside 0..count-1, going round: past the end = back to 0.
	static int Wrap(int index, int count)
	{
		return ((index % count) + count) % count;
	}

	static string OnOff(bool on)
	{
		return on ? "켜짐" : "꺼짐";
	}

	static string Percent(float volume)
	{
		return Mathf.RoundToInt(volume * 100f) + "%";
	}

	// ---------- THE BOTTOM BUTTONS ----------

	void ResetOptions()
	{
		GameSettings.ResetToDefaults();
		message = resetDoneText;
		Rebuild();
	}

	// 저장 데이터 삭제: asks first, because the run can't come back.
	void AskDeleteSave()
	{
		if (!SaveSystem.HasSave())
		{
			message = noSaveText;
			Rebuild();
			return;
		}

		if (confirmBox != null)
			return;

		Image cover = UIBuilder.CreateImage(canvasRect, "ConfirmCover", new Color(0f, 0f, 0f, 0.7f));
		UIBuilder.Fill(cover.rectTransform);
		cover.transform.SetAsLastSibling(); // drawn on top of everything
		confirmBox = cover.gameObject;

		Image box = UIBuilder.CreateImage(cover.rectTransform, "Box", backgroundColor);
		UIBuilder.PlaceAt(box.rectTransform, Vector2.zero, new Vector2(1000f, 400f));

		Text question = UIBuilder.CreateText(box.rectTransform, "Question", confirmDeleteText, activeFont, fontSize);
		question.color = textColor;
		UIBuilder.PlaceAt(question.rectTransform, new Vector2(0f, 70f), new Vector2(940f, 180f));

		CreateButton(box.rectTransform, yesText, dangerColor, new Vector2(-180f, -100f), new Vector2(300f, 90f), DeleteSave);
		CreateButton(box.rectTransform, noText, buttonColor, new Vector2(180f, -100f), new Vector2(300f, 90f), CloseConfirmBox);
	}

	void DeleteSave()
	{
		SaveSystem.Delete();
		RunMemory.Reset();
		StageMemory.Reset();
		CloseConfirmBox();
		message = deletedText;
		Rebuild();
	}

	void CloseConfirmBox()
	{
		if (confirmBox != null)
			Destroy(confirmBox);
		confirmBox = null;
	}
}
