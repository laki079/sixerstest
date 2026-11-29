using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// WHAT THIS FILE IS
// The whole logic of the Loadout SCENE: the screen where the player decides what
// goes inside each card frame before a fight. Every party member gets a column
// listing their frames (1, 2, 3...). Clicking a frame cycles its effect: empty
// (attack), heal, shield, then back to empty. In the real game this scene is
// opened from a Loadout node on the map, and its button ("지도로") saves the
// cards and returns to the map. Opened any other way (for testing), the
// button ("전투 시작") loads the Battle scene.
//
// A frame's number (its speed and strength) never changes here. Only the effect
// inside it does. A SPECIAL card frame (from a Deck Preset, or won on the map)
// is shown in gold as "★ name" and is LOCKED: it can't be clicked.
//
// WHERE THE CHOICES GO
// When you press start they are saved into LoadoutMemory, which survives the
// scene change. The Battle scene reads them back when the fight begins.
//
// SETUP IN THE EDITOR (in the Loadout scene)
//   - Add a Canvas (GameObject > UI > Canvas). Unity adds an EventSystem too.
//   - Add THIS component to the Canvas object.
//   - Fill in Party Data, your Korean Font, and the Battle Scene Name.
// The whole screen is built by code when the scene starts, so there is
// nothing else to design.
// =====================================================================
public class LoadoutScene : MonoBehaviour
{
	[Header("What to show")]
	// The party to set up. The same asset the Battle scene uses.
	public PartyData partyData;

	// The font for the text. Drag your Hangul-capable font here so the Korean
	// names show properly. (Leave empty for Unity's built-in font, which has none.)
	public Font font;

	// The name of the Battle scene to load when the player presses start.
	// It must be in File > Build Profiles > Scene List.
	public string battleSceneName = "SampleScene";

	// The Map scene. When this scene was opened from a Loadout node on the map,
	// the button saves the cards and goes back there instead of starting a battle.
	public string mapSceneName = "MapScene";

	[Header("Text")]
	public string titleText = "카드 효과 설정";
	public string hintText = "카드 틀을 클릭하면 효과가 바뀝니다 (빈 틀은 공격)";
	public string startText = "전투 시작";
	public string backToMapText = "지도로";

	[Header("Look")]
	public Vector2 frameSize = new Vector2(240f, 60f);
	public int fontSize = 30;
	public Color backgroundColor = new Color(0.1f, 0.12f, 0.16f, 1f);
	public Color specialCardColor = new Color(1f, 0.85f, 0.3f);   // locked special card frames

	// ---------- WHAT WE READ FROM THE PARTY ----------
	// One entry per party member, all in the same order.
	private List<string> names = new List<string>();               // their names
	private List<List<int>> numbers = new List<List<int>>();       // each frame's number
	private List<List<CardEffect>> choices = new List<List<CardEffect>>(); // each frame's chosen effect
	private List<List<SpecialCard>> specials = new List<List<SpecialCard>>(); // each frame's special card (null = none)

	private Font activeFont;

	// One frame button: the button itself, and the parts we update when it changes.
	private class FrameView
	{
		public Button button;
		public Text label;
		public Image image;
	}

	// Start() runs once, when the scene begins.
	void Start()
	{
		if (partyData == null || partyData.memberPrefabs.Count == 0)
		{
			Debug.LogError("LoadoutScene: assign a Party Data that has at least one member.");
			return;
		}

		activeFont = (font != null) ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

		RectTransform parent = FindParent();

		if (parent == null)
		{
			Debug.LogError("LoadoutScene: no Canvas found. Add one (GameObject > UI > Canvas).");
			return;
		}

		ReadParty();
		BuildScreen(parent);
	}

	// ---------- READING THE PARTY ----------

	// Looks at each party member's prefab and works out its frames, WITHOUT
	// spawning anything. (A prefab can be read like any object. We only read it.)
	void ReadParty()
	{
		names.Clear();
		numbers.Clear();
		choices.Clear();
		specials.Clear();

		foreach (GameObject prefab in partyData.memberPrefabs)
		{
			if (prefab == null)
				continue;

			Unit unit = prefab.GetComponent<Unit>();

			if (unit == null)
			{
				Debug.LogWarning("LoadoutScene: prefab " + prefab.name + " has no Unit component - skipping it.");
				continue;
			}

			// The deck's frames, with the effects the Deck Preset gives them.
			List<Card> frames = unit.BuildFrames();

			List<int> frameNumbers = new List<int>();
			List<CardEffect> frameEffects = new List<CardEffect>();
			List<SpecialCard> frameSpecials = new List<SpecialCard>();

			foreach (Card frame in frames)
			{
				frameNumbers.Add(frame.number);
				frameEffects.Add(frame.effect);
				frameSpecials.Add(frame.special); // from the Deck Preset, or null
			}

			// Special cards won on the map replace their frames. names.Count is
			// this member's position (they haven't been added to the list yet).
			foreach (KeyValuePair<int, SpecialCard> pair in RunMemory.SpecialCardsOf(names.Count))
			{
				if (pair.Key < frameSpecials.Count)
					frameSpecials[pair.Key] = pair.Value;
			}

			// If the player chose effects before (for example before a Retry),
			// start from those instead. names.Count is this member's position,
			// because they haven't been added to the list yet.
			List<CardEffect> remembered;

			if (LoadoutMemory.TryGet(names.Count, out remembered))
			{
				for (int f = 0; f < frameEffects.Count && f < remembered.Count; f++)
					frameEffects[f] = remembered[f];
			}

			names.Add(unit.unitName);
			numbers.Add(frameNumbers);
			choices.Add(frameEffects);
			specials.Add(frameSpecials);
		}
	}

	// ---------- BUILDING THE SCREEN ----------

	// The area to draw in: the Canvas this component is on (or in), or any Canvas.
	RectTransform FindParent()
	{
		Canvas canvas = GetComponentInParent<Canvas>();

		if (canvas == null)
			canvas = FindAnyObjectByType<Canvas>();

		if (canvas == null)
			return null;

		return (RectTransform)canvas.rootCanvas.transform;
	}

	void BuildScreen(RectTransform parent)
	{
		// Every effect the player can pick, in order. Adding a new effect to
		// CardEffect adds it to this cycle automatically.
		CardEffect[] allEffects = (CardEffect[])System.Enum.GetValues(typeof(CardEffect));

		// A solid background that fills the screen.
		GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
		background.transform.SetParent(parent, false);
		Stretch((RectTransform)background.transform);
		background.GetComponent<Image>().color = backgroundColor;

		// Title and hint at the top.
		CreateText(background.transform, "Title", titleText, fontSize + 14,
			new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -120f), new Vector2(0f, -30f));
		CreateText(background.transform, "Hint", hintText, fontSize - 6,
			new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -175f), new Vector2(0f, -125f));

		// The row that holds one column per party member.
		GameObject columns = new GameObject("Columns", typeof(RectTransform), typeof(HorizontalLayoutGroup));
		columns.transform.SetParent(background.transform, false);

		RectTransform columnsRect = (RectTransform)columns.transform;
		columnsRect.anchorMin = Vector2.zero;
		columnsRect.anchorMax = Vector2.one;
		columnsRect.offsetMin = new Vector2(60f, 170f);   // leaves room for the start button
		columnsRect.offsetMax = new Vector2(-60f, -190f); // leaves room for the title

		HorizontalLayoutGroup row = columns.GetComponent<HorizontalLayoutGroup>();
		row.spacing = 50f;
		row.childAlignment = TextAnchor.UpperCenter;
		row.childControlWidth = true;
		// The row also sets each column's height, using how tall the column WANTS
		// to be (its "preferred height"). Because the row places the column with
		// its real height, the column's top stays just below the title.
		row.childControlHeight = true;
		row.childForceExpandWidth = false;
		row.childForceExpandHeight = false;

		for (int i = 0; i < names.Count; i++)
		{
			Transform column = CreateColumn(columns.transform);

			// The party member's name at the top of their column.
			Text header = CreateText(column, "Name", names[i], fontSize + 4,
				Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
			header.gameObject.AddComponent<LayoutElement>().preferredHeight = frameSize.y + 10f;

			for (int f = 0; f < numbers[i].Count; f++)
			{
				// Copies, so each button remembers its OWN member and frame
				// even though the loop keeps moving on.
				int memberIndex = i;
				int frameIndex = f;
				int number = numbers[i][f];

				FrameView view = CreateFrameButton(column);

				// A special card frame is locked: gold, its name, and no clicking.
				SpecialCard special = specials[i][f];
				if (special != null)
				{
					view.label.text = "★ " + special.DisplayName;
					view.image.color = specialCardColor;

					// "interactable = false" switches the button off. A switched-off
					// button is normally drawn greyed out; making its "disabled"
					// color white keeps the gold as it is.
					ColorBlock colors = view.button.colors;
					colors.disabledColor = Color.white;
					view.button.colors = colors;
					view.button.interactable = false;
					continue; // skip the normal click-to-change setup below
				}

				// Redraws the button to match its current effect.
				System.Action refresh = () =>
				{
					CardEffect effect = choices[memberIndex][frameIndex];
					view.label.text = number + "   " + CardEffectInfo.DisplayName(effect);
					view.image.color = CardEffectInfo.Tint(effect);
				};
				refresh();

				// Clicking moves to the next effect (and wraps back to the first).
				view.button.onClick.AddListener(() =>
				{
					CardEffect current = choices[memberIndex][frameIndex];
					int next = (System.Array.IndexOf(allEffects, current) + 1) % allEffects.Length;
					choices[memberIndex][frameIndex] = allEffects[next];
					refresh();
				});
			}
		}

		CreateStartButton(background.transform);
	}

	// Locks the choices in, then goes back to the map (when opened from a
	// Loadout node) or loads the Battle scene (otherwise, e.g. when testing).
	void OnStartClicked()
	{
		// Save them where the Battle scene can find them.
		LoadoutMemory.Save(choices);

		if (RunMemory.AtLoadoutNode)
		{
			RunMemory.CloseLoadout();
			SceneManager.LoadScene(mapSceneName);
		}
		else
		{
			SceneManager.LoadScene(battleSceneName);
		}
	}

	// Makes a RectTransform fill its whole parent.
	void Stretch(RectTransform rt)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
	}

	// One column: a vertical stack that is exactly as tall as what is inside it.
	// (The row above sets its height. Do not add a ContentSizeFitter here: a child
	// of a layout group that also resizes itself grows from its centre and pokes
	// up over the title.)
	Transform CreateColumn(Transform parent)
	{
		GameObject go = new GameObject("Column", typeof(RectTransform),
			typeof(VerticalLayoutGroup), typeof(LayoutElement));
		go.transform.SetParent(parent, false);

		go.GetComponent<LayoutElement>().preferredWidth = frameSize.x;

		VerticalLayoutGroup stack = go.GetComponent<VerticalLayoutGroup>();
		stack.spacing = 10f;
		stack.childAlignment = TextAnchor.UpperCenter;
		stack.childControlWidth = true;
		stack.childControlHeight = true;
		stack.childForceExpandWidth = true;
		stack.childForceExpandHeight = false;

		return go.transform;
	}

	// One clickable frame: a coloured rectangle with a line of text.
	FrameView CreateFrameButton(Transform parent)
	{
		GameObject go = new GameObject("Frame", typeof(RectTransform),
			typeof(Image), typeof(Button), typeof(LayoutElement));
		go.transform.SetParent(parent, false);

		go.GetComponent<LayoutElement>().preferredHeight = frameSize.y;

		FrameView view = new FrameView();
		view.image = go.GetComponent<Image>();
		view.button = go.GetComponent<Button>();
		view.button.targetGraphic = view.image;
		view.label = CreateText(go.transform, "Label", "", fontSize,
			Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

		// Dark text, so it reads well on the light colours.
		view.label.color = new Color(0.15f, 0.12f, 0.1f);

		return view;
	}

	// The start button at the bottom of the screen.
	void CreateStartButton(Transform parent)
	{
		GameObject go = new GameObject("StartButton", typeof(RectTransform), typeof(Image), typeof(Button));
		go.transform.SetParent(parent, false);

		RectTransform rt = (RectTransform)go.transform;
		rt.anchorMin = new Vector2(0.5f, 0f);
		rt.anchorMax = new Vector2(0.5f, 0f);
		rt.pivot = new Vector2(0.5f, 0f);
		rt.sizeDelta = new Vector2(360f, 90f);
		rt.anchoredPosition = new Vector2(0f, 50f);

		Image image = go.GetComponent<Image>();
		image.color = new Color(0.55f, 0.9f, 0.6f);

		Button button = go.GetComponent<Button>();
		button.targetGraphic = image;
		button.onClick.AddListener(OnStartClicked);

		// The button's words depend on where it leads.
		string buttonText = RunMemory.AtLoadoutNode ? backToMapText : startText;

		Text label = CreateText(go.transform, "Label", buttonText, fontSize + 6,
			Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
		label.color = new Color(0.1f, 0.15f, 0.1f);
	}

	// Makes one centred Text. The anchors and offsets say where it goes inside its parent.
	Text CreateText(Transform parent, string objectName, string content, int size,
		Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
	{
		GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
		go.transform.SetParent(parent, false);

		RectTransform rt = (RectTransform)go.transform;
		rt.anchorMin = anchorMin;
		rt.anchorMax = anchorMax;
		rt.offsetMin = offsetMin;
		rt.offsetMax = offsetMax;

		Text text = go.GetComponent<Text>();
		text.font = activeFont;
		text.fontSize = size;
		text.text = content;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = Color.white;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.verticalOverflow = VerticalWrapMode.Overflow;

		// Let the button or panel underneath catch the mouse, not the text.
		text.raycastTarget = false;

		return text;
	}
}
