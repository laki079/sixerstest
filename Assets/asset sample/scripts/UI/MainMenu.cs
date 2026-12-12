using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// WHAT THIS FILE IS
// The main menu, in its own scene (MainMenu), where the game starts. It shows
// the game's title (or a logo picture) over an optional background picture,
// and four buttons:
//   시작      a NEW run: opens the map (where the party select screen appears).
//             If a run is saved, a box asks first, because it will be lost.
//   이어하기  carries on with the saved run (see SaveSystem): the map, or the
//             rest room, or the battle the game was closed in (from its start).
//             Only clickable while there is a save (or a run in memory).
//   설정      opens the Options scene (see OptionsScreen)
//   게임 종료 closes the game (see GameQuit)
// The map's "메인 메뉴" button and Retry on the end screen come back here.
//
// SETUP IN THE EDITOR (in the MainMenu scene)
//   - Add a Canvas (GameObject > UI > Canvas). Unity adds an EventSystem too.
//   - Add THIS component to the Canvas object and drag in your Korean font.
//   - Fill in Party Data, Map and Reward Pool (the same assets the other
//     scenes use): 이어하기 finds the saved characters, artifacts and effects
//     in them by name.
//   - Optional: a Background picture and a Logo picture.
//   - Put the scene FIRST in File > Build Profiles > Scene List.
// The whole screen is built by code when the scene starts.
// =====================================================================
public class MainMenu : MonoBehaviour
{
	// The font for the text. Drag your Hangul-capable font here.
	public Font font;

	// The map scene, opened by 시작 and 이어하기. It must be in the Scene List.
	public string mapSceneName = "MapScene";

	// Where 이어하기 may also go: the battle or the rest room the game was
	// closed in. Also in the Scene List.
	public string battleSceneName = "SampleScene";
	public string restSceneName = "RestScene";

	// The options scene, opened by 설정 (see OptionsScreen). Also in the Scene List.
	public string optionsSceneName = "OptionsScene";

	// DEV ONLY (remove before release): a "[개발] 개발자 옵션" button in the
	// top-right corner that opens the developer options (see DevOptionsScreen).
	// Untick to hide it. Its scene must be in the Scene List too.
	public bool showDevOptionsButton = true;
	public string devOptionsSceneName = "DevOptionsScene";

	[Header("For loading a save")]
	// The assets a save is looked up in (see SaveLookup).
	public PartyData partyData;
	public MapData map;
	public RewardPool rewardPool;

	[Header("Title and pictures")]
	public string gameTitle = "게임 제목";

	// Optional: a picture that fills the whole screen behind everything.
	public Sprite backgroundPicture;

	// Optional: a logo picture shown INSTEAD of the title text.
	public Sprite logoPicture;
	public Vector2 logoSize = new Vector2(900f, 300f);

	[Header("Text")]
	public string startText = "시작";
	public string continueText = "이어하기";
	public string settingsText = "설정";
	public string exitText = "게임 종료";
	public string notReadyText = "준비 중입니다";
	public string badSaveText = "저장된 모험을 불러올 수 없습니다";
	public string confirmText = "진행 중인 모험이 사라집니다.\n새로 시작할까요?";
	public string yesText = "예";
	public string noText = "아니요";

	[Header("Look")]
	public int fontSize = 36;
	public int titleFontSize = 96;
	public Vector2 buttonSize = new Vector2(400f, 90f);
	public float buttonGap = 24f;
	public Color backgroundColor = new Color(0.1f, 0.12f, 0.16f, 1f);
	public Color titleColor = new Color(1f, 0.92f, 0.75f);
	public Color buttonColor = new Color(0.85f, 0.85f, 0.9f);
	public Color startColor = new Color(0.6f, 0.95f, 0.6f);
	public Color disabledColor = new Color(0.45f, 0.45f, 0.5f);
	public Color buttonTextColor = new Color(0.12f, 0.1f, 0.08f);

	// ---------- PRIVATE ----------
	private Font activeFont;
	private Text messageText;      // the small line under the buttons ("준비 중입니다")
	private GameObject confirmBox; // the "새로 시작할까요?" box, while it is open

	void Start()
	{
		// DEV ONLY: leaving a test battle through 메인 메뉴 ends test mode, so
		// the next battle is a normal one (see TestBattleMemory).
		TestBattleMemory.Active = false;

		activeFont = UIBuilder.FontOrDefault(font);

		RectTransform canvasRect = UIBuilder.FindCanvasRoot(this);
		if (canvasRect == null)
		{
			Debug.LogError("MainMenu: no Canvas found. Add one (GameObject > UI > Canvas).");
			return;
		}

		if (font == null)
			Debug.LogWarning("MainMenu: no Font assigned. Unity's built-in font has no Korean letters, so the text will be blank.");

		Build(canvasRect);
	}

	// ---------- THE BUTTONS ----------

	// True if there is a run 이어하기 can carry on with.
	bool HasRun()
	{
		return SaveSystem.HasSave() || RunMemory.HasChosenParty;
	}

	// 시작: with a run saved, ask first (it would be lost); else start at once.
	void OnStartClicked()
	{
		if (HasRun())
			ShowConfirmBox();
		else
			StartNewRun();
	}

	// A new run. The old save is deleted, and RunMemory and StageMemory forget
	// everything, exactly like Retry, so an old run can't leak into the new one.
	void StartNewRun()
	{
		SaveSystem.Delete();
		RunMemory.Reset();
		StageMemory.Reset();
		SceneManager.LoadScene(mapSceneName);
	}

	// 이어하기: loads the save file into RunMemory, then opens the scene the
	// run was in. (Without a file, a run still in memory goes to the map.)
	void ContinueRun()
	{
		RunSaveData data = SaveSystem.Load();

		if (data == null)
		{
			if (RunMemory.HasChosenParty)
				SceneManager.LoadScene(mapSceneName);
			else
				ShowMessage(badSaveText);
			return;
		}

		SaveLookup lookup = new SaveLookup(partyData, map, rewardPool);
		if (!RunMemory.Restore(data, map, lookup))
		{
			ShowMessage(badSaveText);
			return;
		}

		StageMemory.Reset();

		if (RunMemory.InMapBattle)
			SceneManager.LoadScene(battleSceneName); // the fight starts over
		else if (RunMemory.InRest)
			SceneManager.LoadScene(restSceneName);
		else
			SceneManager.LoadScene(mapSceneName);
	}

	// 설정: opens the Options scene (see OptionsScreen). With no scene name
	// set, it just says it isn't ready.
	void OpenSettings()
	{
		if (string.IsNullOrEmpty(optionsSceneName))
			ShowMessage(notReadyText);
		else
			SceneManager.LoadScene(optionsSceneName);
	}

	void ShowMessage(string text)
	{
		if (messageText != null)
			messageText.text = text;
	}

	// ---------- BUILDING THE SCREEN ----------

	void Build(RectTransform canvasRect)
	{
		// The background: the picture if there is one, else a plain color.
		Image background = UIBuilder.CreateImage(canvasRect, "MainMenu",
			backgroundPicture != null ? Color.white : backgroundColor);
		UIBuilder.Fill(background.rectTransform);
		if (backgroundPicture != null)
			background.sprite = backgroundPicture;
		RectTransform root = background.rectTransform;

		// The title: the logo picture, or the title text.
		if (logoPicture != null)
		{
			Image logo = UIBuilder.CreateImage(root, "Logo", Color.white);
			logo.sprite = logoPicture;
			logo.preserveAspect = true; // never squash the picture
			UIBuilder.PlaceAt(logo.rectTransform, new Vector2(0f, 250f), logoSize);
		}
		else
		{
			Text title = UIBuilder.CreateText(root, "Title", gameTitle, activeFont, titleFontSize);
			title.color = titleColor;
			UIBuilder.PlaceAt(title.rectTransform, new Vector2(0f, 250f), new Vector2(1600f, 200f));
		}

		// The buttons, in a column under the title.
		// "Is there a run?" decides whether 이어하기 can be clicked.
		bool canContinue = HasRun();
		float y = 20f;
		float step = buttonSize.y + buttonGap;

		CreateMenuButton(root, startText, startColor, true, new Vector2(0f, y), buttonSize, OnStartClicked);
		y -= step;
		CreateMenuButton(root, continueText, buttonColor, canContinue, new Vector2(0f, y), buttonSize, ContinueRun);
		y -= step;
		CreateMenuButton(root, settingsText, buttonColor, true, new Vector2(0f, y), buttonSize, OpenSettings);
		y -= step;
		CreateMenuButton(root, exitText, buttonColor, true, new Vector2(0f, y), buttonSize, GameQuit.Quit);
		y -= step;

		// The message line under the buttons (empty until it has something to say).
		messageText = UIBuilder.CreateText(root, "Message", "", activeFont, fontSize - 6);
		messageText.color = titleColor;
		UIBuilder.PlaceAt(messageText.rectTransform, new Vector2(0f, y + 20f), new Vector2(1000f, 60f));

		// DEV ONLY: the developer options button, top-right.
		if (showDevOptionsButton && !string.IsNullOrEmpty(devOptionsSceneName))
			UIBuilder.CreateCornerButton(root, "DevOptions", "[개발] 개발자 옵션", activeFont, fontSize - 10,
				new Vector2(280f, 64f), new Color(1f, 0.6f, 0.5f), buttonTextColor,
				() => SceneManager.LoadScene(devOptionsSceneName));
	}

	// The "새로 시작할까요?" box: a dark cover over the whole menu (so nothing
	// behind it can be clicked) with the question and 예 / 아니요 side by side.
	void ShowConfirmBox()
	{
		if (confirmBox != null)
			return;

		Image cover = UIBuilder.CreateImage(UIBuilder.FindCanvasRoot(this), "ConfirmCover", new Color(0f, 0f, 0f, 0.7f));
		UIBuilder.Fill(cover.rectTransform);
		cover.transform.SetAsLastSibling(); // drawn on top of everything
		confirmBox = cover.gameObject;

		Image box = UIBuilder.CreateImage(cover.rectTransform, "Box", backgroundColor);
		UIBuilder.PlaceAt(box.rectTransform, Vector2.zero, new Vector2(900f, 400f));

		Text question = UIBuilder.CreateText(box.rectTransform, "Question", confirmText, activeFont, fontSize);
		question.color = titleColor;
		UIBuilder.PlaceAt(question.rectTransform, new Vector2(0f, 70f), new Vector2(840f, 180f));

		Vector2 smallButton = new Vector2(300f, buttonSize.y);
		CreateMenuButton(box.rectTransform, yesText, startColor, true, new Vector2(-180f, -100f), smallButton, StartNewRun);
		CreateMenuButton(box.rectTransform, noText, buttonColor, true, new Vector2(180f, -100f), smallButton, CloseConfirmBox);
	}

	void CloseConfirmBox()
	{
		if (confirmBox != null)
			Destroy(confirmBox);
		confirmBox = null;
	}

	// One menu button with a label, its centre "position" pixels from the
	// middle of its parent.
	//   usable = false: grey and not clickable
	void CreateMenuButton(RectTransform parent, string label, Color color, bool usable,
		Vector2 position, Vector2 size, System.Action onClick)
	{
		Button button = UIBuilder.CreateButton(parent, "Button " + label, usable ? color : disabledColor, onClick);
		button.interactable = usable;
		UIBuilder.PlaceAt((RectTransform)button.transform, position, size);

		Text text = UIBuilder.CreateText(button.transform, "Label", label, activeFont, fontSize);
		UIBuilder.Fill(text.rectTransform);
		text.color = buttonTextColor;
	}
}
