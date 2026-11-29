using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// WHAT THIS FILE IS
// The reward panel shown after winning a battle on the map. A reward is
// either an ARTIFACT or a SPECIAL CARD. It works in up to three parts:
//   1. "보상을 선택하세요": up to 3 reward cards (name, description, and
//      whether it is a 유물 or a 특수 카드). Click one, or 건너뛰기 to take nothing.
//   2. "...을(를) 누가 가질까요?": one button per party member. 뒤로 = back to part 1.
//   3. Special cards only: "어느 카드와 바꿀까요?": that member's frames. Click
//      the frame the special card replaces. 뒤로 = back to part 2.
// When the player is done, it disappears and tells Battle System, which then
// shows the normal end screen. Battle System decides WHICH rewards to offer.
//
// SETUP IN THE EDITOR (in the Battle scene)
//   - Add THIS component to the battle scene's Canvas (or any object inside it).
//   - Drag your Korean font into Font.
//   - Drag the object into Battle System's "Reward Screen" field.
// The panel itself is built by code each time it is shown.
// =====================================================================
public class RewardScreen : MonoBehaviour
{
	public Font font;

	[Header("Text")]
	public string chooseRewardText = "보상을 선택하세요";
	public string chooseMemberText = "을(를) 누가 가질까요?";
	public string chooseFrameText = "어느 카드와 바꿀까요?";
	public string artifactTypeText = "유물";
	public string specialCardTypeText = "특수 카드";
	public string skipText = "건너뛰기";
	public string backText = "뒤로";

	[Header("Look")]
	public int fontSize = 30;
	public Vector2 cardSize = new Vector2(420f, 320f);
	public Vector2 memberButtonSize = new Vector2(380f, 100f);
	public Vector2 frameButtonSize = new Vector2(220f, 150f);
	public Color overlayColor = new Color(0f, 0f, 0f, 0.8f);
	public Color cardColor = new Color(0.95f, 0.88f, 0.65f);
	public Color specialCardColor = new Color(1f, 0.85f, 0.3f);
	public Color memberColor = new Color(0.75f, 0.85f, 1f);
	public Color smallButtonColor = new Color(0.7f, 0.7f, 0.7f);
	public Color darkTextColor = new Color(0.12f, 0.1f, 0.08f);

	// ---------- PRIVATE ----------
	private Font activeFont;
	private GameObject panelRoot;          // everything we built, so it can be removed
	// The rewards being offered. Artifact and SpecialCard are both kinds of
	// ScriptableObject, so one list can hold either; "is" tells them apart.
	private List<ScriptableObject> offers;
	private List<Unit> party;              // who can receive one
	// What to call when done: the chosen reward, the member position, and the
	// frame position (special cards only; -1 for an artifact).
	// (null, -1, -1) = the player skipped.
	private System.Action<ScriptableObject, int, int> onDone;

	// Shows the panel.
	//   offers = the rewards to choose from (1 to 3), artifacts and/or special cards
	//   party  = the party members, in party order
	//   done   = called once at the end with the choice
	public void Show(List<ScriptableObject> offers, List<Unit> party, System.Action<ScriptableObject, int, int> done)
	{
		this.offers = offers;
		this.party = party;
		onDone = done;

		activeFont = (font != null) ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

		ShowRewardChoice();
	}

	// ---------- READING A REWARD (artifact or special card) ----------
	// "(SpecialCard)reward" is a "cast": it tells C# "I know this is a
	// SpecialCard", so its fields can be used. The "is" check makes sure first.

	string RewardName(ScriptableObject reward)
	{
		if (reward is SpecialCard)
			return ((SpecialCard)reward).DisplayName;
		return ((Artifact)reward).artifactName;
	}

	string RewardDescription(ScriptableObject reward)
	{
		if (reward is SpecialCard)
			return ((SpecialCard)reward).description;
		return ((Artifact)reward).description;
	}

	Sprite RewardIcon(ScriptableObject reward)
	{
		if (reward is SpecialCard)
			return ((SpecialCard)reward).icon;
		return ((Artifact)reward).icon;
	}

	// ---------- PART 1: PICK A REWARD ----------

	void ShowRewardChoice()
	{
		RectTransform root = NewPanel();

		CreateText(root, "Title", chooseRewardText, fontSize + 14, new Vector2(0f, 300f), new Vector2(1600f, 100f));

		for (int i = 0; i < offers.Count; i++)
		{
			// Spread the cards around the middle: with 3 cards the x positions are -460, 0, 460.
			float x = (i - (offers.Count - 1) / 2f) * (cardSize.x + 40f);

			// A copy of the loop value, so each button remembers its OWN reward.
			ScriptableObject reward = offers[i];
			CreateRewardCard(root, reward, new Vector2(x, 20f), () => ShowMemberChoice(reward));
		}

		CreateButton(root, "Skip", skipText, new Vector2(0f, -300f), new Vector2(300f, 80f),
			smallButtonColor, () => Finish(null, -1, -1));
	}

	// One reward card: an optional icon, the name, the description, and what
	// kind of reward it is along the bottom.
	void CreateRewardCard(RectTransform parent, ScriptableObject reward, Vector2 position, System.Action onClick)
	{
		bool isSpecial = reward is SpecialCard;

		GameObject card = CreateButton(parent, "Card", "", position, cardSize,
			isSpecial ? specialCardColor : cardColor, onClick);
		RectTransform cardRect = (RectTransform)card.transform;

		// With an icon, the text starts lower to make room for it.
		float textTop = 20f;
		Sprite icon = RewardIcon(reward);

		if (icon != null)
		{
			GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
			iconObject.transform.SetParent(cardRect, false);

			RectTransform iconRect = (RectTransform)iconObject.transform;
			iconRect.anchorMin = new Vector2(0.5f, 1f);
			iconRect.anchorMax = new Vector2(0.5f, 1f);
			iconRect.pivot = new Vector2(0.5f, 1f);
			iconRect.sizeDelta = new Vector2(80f, 80f);
			iconRect.anchoredPosition = new Vector2(0f, -15f);

			Image iconImage = iconObject.GetComponent<Image>();
			iconImage.sprite = icon;
			iconImage.preserveAspect = true;
			iconImage.raycastTarget = false;

			textTop = 105f;
		}

		// The name, near the top of the card.
		Text nameText = CreateStretchedText(cardRect, "Name", RewardName(reward), fontSize + 2,
			new Vector2(15f, -textTop - 50f), new Vector2(-15f, -textTop));
		nameText.color = darkTextColor;
		nameText.fontStyle = FontStyle.Bold;

		// The description fills the middle, wrapping onto new lines.
		Text descText = CreateStretchedText(cardRect, "Description", RewardDescription(reward), fontSize - 6,
			new Vector2(20f, 60f), new Vector2(-20f, -textTop - 60f));
		descText.color = darkTextColor;
		descText.alignment = TextAnchor.UpperCenter;
		descText.horizontalOverflow = HorizontalWrapMode.Wrap;

		// The kind of reward, in a strip 15 to 55 pixels above the card's bottom
		// edge. (offsetMax is measured from the TOP edge, hence "- cardSize.y".)
		Text typeText = CreateStretchedText(cardRect, "Type", isSpecial ? specialCardTypeText : artifactTypeText,
			fontSize - 8, new Vector2(15f, 15f), new Vector2(-15f, 55f - cardSize.y));
		typeText.color = darkTextColor;
	}

	// ---------- PART 2: PICK WHO GETS IT ----------

	void ShowMemberChoice(ScriptableObject reward)
	{
		RectTransform root = NewPanel();

		CreateText(root, "Title", RewardName(reward) + chooseMemberText, fontSize + 10,
			new Vector2(0f, 250f), new Vector2(1600f, 100f));

		for (int i = 0; i < party.Count; i++)
		{
			float x = (i - (party.Count - 1) / 2f) * (memberButtonSize.x + 40f);

			Unit member = party[i];
			int memberIndex = i; // a copy, so each button remembers its OWN member

			// An artifact is given straight away; a special card still needs a frame.
			System.Action onClick;
			if (reward is SpecialCard)
				onClick = () => ShowFrameChoice(reward, memberIndex);
			else
				onClick = () => Finish(reward, memberIndex, -1);

			string label = member.unitName + "  " + member.currentHP + "/" + member.maxHP;
			CreateButton(root, "Member", label, new Vector2(x, 20f), memberButtonSize,
				memberColor, onClick);
		}

		CreateButton(root, "Back", backText, new Vector2(0f, -250f), new Vector2(300f, 80f),
			smallButtonColor, ShowRewardChoice);
	}

	// ---------- PART 3 (special cards only): PICK WHICH FRAME IT REPLACES ----------

	void ShowFrameChoice(ScriptableObject reward, int memberIndex)
	{
		RectTransform root = NewPanel();
		Unit member = party[memberIndex];

		CreateText(root, "Title", member.unitName + ", " + chooseFrameText, fontSize + 10,
			new Vector2(0f, 250f), new Vector2(1600f, 100f));

		// The member's deck as it is now (loadout and earlier special cards included).
		List<Card> frames = member.BuildFrames();

		for (int i = 0; i < frames.Count; i++)
		{
			float x = (i - (frames.Count - 1) / 2f) * (frameButtonSize.x + 20f);

			Card frame = frames[i];
			int frameIndex = i; // a copy, so each button remembers its OWN frame

			// A frame shows its number and effect; a special card shows ★ and its name.
			// "\n" starts a new line.
			string label = frame.IsSpecial
				? "★\n" + frame.special.DisplayName
				: frame.number + "\n" + CardEffectInfo.DisplayName(frame.effect);
			Color color = frame.IsSpecial ? specialCardColor : CardEffectInfo.Tint(frame.effect);

			CreateButton(root, "Frame", label, new Vector2(x, 20f), frameButtonSize,
				color, () => Finish(reward, memberIndex, frameIndex));
		}

		CreateButton(root, "Back", backText, new Vector2(0f, -250f), new Vector2(300f, 80f),
			smallButtonColor, () => ShowMemberChoice(reward));
	}

	// ---------- DONE ----------

	// Removes the panel and reports the choice ((null, -1, -1) = skipped).
	void Finish(ScriptableObject reward, int memberIndex, int frameIndex)
	{
		if (panelRoot != null)
			Destroy(panelRoot);

		if (onDone != null)
			onDone(reward, memberIndex, frameIndex);
	}

	// ---------- BUILDING BLOCKS ----------

	// Removes the old panel (if any) and makes a fresh dark overlay that covers
	// the whole screen. The overlay also blocks clicks on the battle behind it.
	RectTransform NewPanel()
	{
		if (panelRoot != null)
			Destroy(panelRoot);

		Canvas canvas = GetComponentInParent<Canvas>();
		if (canvas == null)
			canvas = FindAnyObjectByType<Canvas>();

		panelRoot = new GameObject("RewardPanel", typeof(RectTransform), typeof(Image));
		panelRoot.transform.SetParent(canvas.rootCanvas.transform, false);

		// The last child of a Canvas is drawn on top of everything else.
		panelRoot.transform.SetAsLastSibling();

		RectTransform rt = (RectTransform)panelRoot.transform;
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;

		panelRoot.GetComponent<Image>().color = overlayColor;

		return rt;
	}

	// A coloured button with a centred label, placed relative to the middle of
	// its parent. Returns the button's object.
	GameObject CreateButton(RectTransform parent, string objectName, string label, Vector2 position,
		Vector2 size, Color color, System.Action onClick)
	{
		GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
		go.transform.SetParent(parent, false);

		RectTransform rt = (RectTransform)go.transform;
		rt.anchorMin = new Vector2(0.5f, 0.5f);
		rt.anchorMax = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = size;
		rt.anchoredPosition = position;

		Image image = go.GetComponent<Image>();
		image.color = color;

		Button button = go.GetComponent<Button>();
		button.targetGraphic = image;
		button.onClick.AddListener(() => onClick());

		if (!string.IsNullOrEmpty(label))
		{
			Text text = CreateStretchedText(rt, "Label", label, fontSize, Vector2.zero, Vector2.zero);
			text.color = darkTextColor;
		}

		return go;
	}

	// A centred Text of a fixed size, placed relative to the middle of its parent.
	Text CreateText(RectTransform parent, string objectName, string content, int size,
		Vector2 position, Vector2 boxSize)
	{
		Text text = MakeText(parent, objectName, content, size);

		RectTransform rt = (RectTransform)text.transform;
		rt.anchorMin = new Vector2(0.5f, 0.5f);
		rt.anchorMax = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = boxSize;
		rt.anchoredPosition = position;

		return text;
	}

	// A Text that fills its parent, minus the given offsets (like the Rect
	// Transform's Left/Bottom and Right/Top numbers).
	Text CreateStretchedText(RectTransform parent, string objectName, string content, int size,
		Vector2 offsetMin, Vector2 offsetMax)
	{
		Text text = MakeText(parent, objectName, content, size);

		RectTransform rt = (RectTransform)text.transform;
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = offsetMin;
		rt.offsetMax = offsetMax;

		return text;
	}

	// The shared part of making a Text.
	Text MakeText(RectTransform parent, string objectName, string content, int size)
	{
		GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
		go.transform.SetParent(parent, false);

		Text text = go.GetComponent<Text>();
		text.font = activeFont;
		text.fontSize = size;
		text.text = content;
		text.alignment = TextAnchor.MiddleCenter;
		text.color = Color.white;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.verticalOverflow = VerticalWrapMode.Overflow;
		text.raycastTarget = false; // let the button underneath catch the mouse

		return text;
	}
}
