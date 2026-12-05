using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// WHAT THIS FILE IS
// The party select screen, shown on the map at the start of every run
// (after Retry or a defeat too, because the whole run starts over).
// Every character in Party Data's Roster gets a card with their picture,
// name, HP, deck and description. Click a card to add that character to the
// party: the FIRST one clicked stands in slot 1, the second in slot 2, and so
// on (a number on the card shows it). Click a picked card again to take it
// back out. "출발" only works once the party is full.
//
// SETUP IN THE EDITOR (in the Map scene)
//   - Add THIS component to the Map scene's Canvas (or any object inside it).
//   - Drag your Korean font into Font.
//   - Drag the object into Map Screen's "Party Select" field.
//   - Fill in Roster on your Party Data asset (all six characters).
// The panel itself is built by code each time it changes (see UIBuilder).
// =====================================================================
public class PartySelectScreen : MonoBehaviour
{
	public Font font;

	// How many characters make a party.
	public int partySize = 3;

	[Header("Text")]
	public string titleText = "파티를 선택하세요";
	public string startText = "출발";
	public string hpText = "HP";
	public string exitText = "게임 종료";

	[Header("Look")]
	public int fontSize = 30;
	public Vector2 cardSize = new Vector2(560f, 300f);
	public float pictureSize = 200f;
	public Color backgroundColor = new Color(0.1f, 0.12f, 0.16f, 1f);
	public Color cardColor = new Color(0.85f, 0.85f, 0.9f);
	public Color pickedColor = new Color(1f, 0.85f, 0.4f);
	public Color badgeColor = new Color(0.2f, 0.15f, 0.1f);
	public Color startColor = new Color(0.6f, 0.95f, 0.6f);
	public Color disabledColor = new Color(0.45f, 0.45f, 0.5f);
	public Color darkTextColor = new Color(0.12f, 0.1f, 0.08f);

	// How much effect names in the deck line are darkened (0 = the effect's own
	// color, 1 = the dark text color).
	[Range(0f, 1f)] public float effectColorDarken = 0.4f;

	// ---------- PRIVATE ----------
	private Font activeFont;
	private GameObject panelRoot;                             // everything we built
	private List<GameObject> roster;                          // who can be picked
	private List<GameObject> picked = new List<GameObject>(); // in slot order
	private System.Action<List<GameObject>> onDone;

	// How many must be picked: the party size, or fewer if the roster is smaller.
	int Needed => Mathf.Min(partySize, roster.Count);

	// Shows the screen.
	//   roster = every character to choose from (prefabs with a Unit on them)
	//   done   = called once with the picked party, in slot order
	public void Show(List<GameObject> roster, System.Action<List<GameObject>> done)
	{
		// Keep only real characters: no empty entries, no prefabs without a Unit.
		this.roster = roster.FindAll(p => p != null && p.GetComponent<Unit>() != null);
		onDone = done;
		picked.Clear();

		activeFont = UIBuilder.FontOrDefault(font);
		Rebuild();
	}

	// ---------- CLICKS ----------

	// Adds a character to the party, or takes them out if already in it.
	void Toggle(GameObject character)
	{
		if (picked.Contains(character))
			picked.Remove(character);  // the ones after move up one slot
		else if (picked.Count < Needed)
			picked.Add(character);

		Rebuild();
	}

	void StartRun()
	{
		if (picked.Count < Needed)
			return;

		if (panelRoot != null)
			Destroy(panelRoot);

		if (onDone != null)
			onDone(picked);
	}

	// ---------- BUILDING THE SCREEN ----------

	// Throws the old panel away and builds it again from "picked".
	void Rebuild()
	{
		if (panelRoot != null)
			Destroy(panelRoot);

		Image background = UIBuilder.CreateImage(UIBuilder.FindCanvasRoot(this), "PartySelect", backgroundColor);
		panelRoot = background.gameObject;
		panelRoot.transform.SetAsLastSibling(); // drawn on top of everything
		RectTransform root = background.rectTransform;
		UIBuilder.Fill(root);

		// The title, with how many are picked, like "파티를 선택하세요 (2/3)".
		Text title = UIBuilder.CreateText(root, "Title", titleText + " (" + picked.Count + "/" + Needed + ")",
			activeFont, fontSize + 14);
		UIBuilder.PlaceAt(title.rectTransform, new Vector2(0f, 440f), new Vector2(1600f, 100f));

		// The cards in a grid, 3 per row, centred on the screen.
		int columns = Mathf.Max(1, Mathf.Min(3, roster.Count));
		int rows = Mathf.CeilToInt(roster.Count / (float)columns);

		for (int i = 0; i < roster.Count; i++)
		{
			int column = i % columns;  // % = the remainder after dividing
			int row = i / columns;     // whole-number division drops the remainder

			float x = (column - (columns - 1) / 2f) * (cardSize.x + 30f);
			float y = ((rows - 1) / 2f - row) * (cardSize.y + 30f) + 20f;

			CreateCharacterCard(root, roster[i], new Vector2(x, y));
		}

		// The start button: green and clickable only when the party is full.
		bool ready = picked.Count == Needed;
		Button start = UIBuilder.CreateButton(root, "Start", ready ? startColor : disabledColor, StartRun);
		start.interactable = ready;
		UIBuilder.PlaceAt((RectTransform)start.transform, new Vector2(0f, -440f), new Vector2(320f, 90f));

		Text startLabel = UIBuilder.CreateText(start.transform, "Label", startText, activeFont, fontSize + 4);
		UIBuilder.Fill(startLabel.rectTransform);
		startLabel.color = darkTextColor;

		// "게임 종료" in the top-right corner closes the game (see GameQuit).
		UIBuilder.CreateCornerButton(root, "Exit", exitText, activeFont, fontSize - 6,
			new Vector2(220f, 70f), cardColor, darkTextColor, GameQuit.Quit);
	}

	// One character's card: picture on the left; name and HP, deck and
	// description on the right; the slot number in the corner once picked.
	void CreateCharacterCard(RectTransform parent, GameObject character, Vector2 position)
	{
		// We only READ the prefab here, nothing is spawned.
		Unit unit = character.GetComponent<Unit>();
		int slot = picked.IndexOf(character); // -1 = not picked

		Button card = UIBuilder.CreateButton(parent, "Character " + unit.unitName,
			slot >= 0 ? pickedColor : cardColor, () => Toggle(character));
		RectTransform cardRect = (RectTransform)card.transform;
		UIBuilder.PlaceAt(cardRect, position, cardSize);

		// The picture: the sprite on the prefab (or a grey square if it has none).
		// GetComponentInChildren also looks at child objects, where sprites
		// usually are. "true" = include ones that are switched off.
		SpriteRenderer spriteRenderer = character.GetComponentInChildren<SpriteRenderer>(true);
		Sprite sprite = spriteRenderer != null ? spriteRenderer.sprite : null;

		Image picture = UIBuilder.CreateImage(cardRect, "Picture", sprite != null ? Color.white : disabledColor);
		picture.sprite = sprite;
		picture.preserveAspect = true;
		picture.raycastTarget = false;
		RectTransform pictureRect = picture.rectTransform;
		pictureRect.anchorMin = new Vector2(0f, 0.5f);
		pictureRect.anchorMax = new Vector2(0f, 0.5f);
		pictureRect.pivot = new Vector2(0f, 0.5f);
		pictureRect.sizeDelta = new Vector2(pictureSize, pictureSize);
		pictureRect.anchoredPosition = new Vector2(20f, 0f);

		// Everything else sits right of the picture.
		float left = pictureSize + 40f;

		// Name and HP, in a 55-pixel strip at the top.
		Text nameText = CreateCardText(cardRect, "Name", unit.unitName + "   " + hpText + " " + unit.maxHP,
			fontSize, left, 15f, 55f);
		nameText.fontStyle = FontStyle.Bold;

		// The deck, in the strip below it.
		CreateCardText(cardRect, "Deck", DeckText(unit), fontSize - 10, left, 75f, 50f);

		// The description fills the rest, wrapping onto new lines.
		// A special ability, if the character has one, is added below it in bold.
		string description = unit.description;
		if (unit.ability != null)
			description += "\n<b>" + unit.ability.abilityName + "</b>: " + unit.ability.description;

		Text descriptionText = CreateCardText(cardRect, "Description", description, fontSize - 8,
			left, 130f, cardSize.y - 145f);
		descriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;
		descriptionText.alignment = TextAnchor.UpperLeft;

		// The slot number in the top-right corner, once picked (1, 2, 3).
		if (slot >= 0)
		{
			Image badge = UIBuilder.CreateImage(cardRect, "Slot", badgeColor);
			badge.raycastTarget = false;
			RectTransform badgeRect = badge.rectTransform;
			badgeRect.anchorMin = new Vector2(1f, 1f);
			badgeRect.anchorMax = new Vector2(1f, 1f);
			badgeRect.pivot = new Vector2(1f, 1f);
			badgeRect.sizeDelta = new Vector2(56f, 56f);
			badgeRect.anchoredPosition = new Vector2(-10f, -10f);

			Text number = UIBuilder.CreateText(badge.transform, "Number", (slot + 1).ToString(), activeFont, fontSize);
			UIBuilder.Fill(number.rectTransform);
		}
	}

	// A left-aligned dark Text in a strip of the card: "left" pixels from the
	// card's left edge, "top" pixels down from its top edge, "height" tall.
	// (A Text that is too long for the strip just runs past it, so keep
	// descriptions short.)
	Text CreateCardText(RectTransform card, string objectName, string content, int size,
		float left, float top, float height)
	{
		Text text = UIBuilder.CreateText(card, objectName, content, activeFont, size);
		text.alignment = TextAnchor.MiddleLeft;
		text.color = darkTextColor;

		// Anchored to the card's top edge (anchor y = 1), stretched across it.
		UIBuilder.SetAnchors(text.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
			new Vector2(left, -top - height), new Vector2(-20f, -top));
		return text;
	}

	// The deck in one line, like "3  5  7  9  7 치료  8 방어". Effect cards are
	// written in bold, in their effect's color, so they stand out.
	string DeckText(Unit unit)
	{
		List<string> parts = new List<string>();

		foreach (Card frame in unit.BuildFrames())
		{
			if (frame.IsAttack)
			{
				parts.Add(frame.number.ToString());
				continue;
			}

			// "Rich text": a Text can read small tags inside its words, like
			// <b>bold</b> and <color=#RRGGBB>colored</color>. The effect color is
			// mixed with the dark text color first, because light colors (gold)
			// are hard to read on the light card.
			Color color = Color.Lerp(frame.effect.color, darkTextColor, effectColorDarken);
			string hex = ColorUtility.ToHtmlStringRGB(color);
			parts.Add("<b><color=#" + hex + ">" + frame.number + " " + frame.EffectName + "</color></b>");
		}

		return string.Join("  ", parts);
	}
}
