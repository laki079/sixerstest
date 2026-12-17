using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// WHAT THIS FILE IS
// The rest room, shown on the map when the party enters a Rest node. It plays
// out like a visual novel: the party members who talk stand in a row (the one
// speaking is lit up, the others are dimmed) and a box at the bottom shows
// the speaker's name and line. Click the box for the next line. After the
// last line the whole party heals a part of their max HP, the result is
// shown, and one more click goes back to the map.
//
// Which conversation plays: a random one from Conversations whose speakers
// are all in the party and that wasn't seen yet this run (see
// RestConversation). If every fitting one was seen, a seen one may repeat.
// If none fits at all, the party just heals.
//
// It lives in its OWN scene (RestScene), so more things can be added to the
// rest room later. The map loads that scene when a Rest node is entered; the
// room starts by itself and loads the map again at the end.
//
// SETUP IN THE EDITOR (in the Rest scene)
//   - Add THIS component to the Rest scene's Canvas (or any object inside it).
//   - Drag your Korean font into Font, and MyParty into Party Data.
//   - Drag your Rest Conversation assets into Conversations.
//   - The scene must be in File > Build Profiles > Scene List.
// The screen is built by code each time it changes (see UIBuilder).
// =====================================================================
public class RestRoom : MonoBehaviour
{
	public Font font;

	// The party (the same asset the Map and Battle scenes use). The party
	// picked this run comes from RunMemory; this is only the fallback.
	public PartyData partyData;

	// The scene to go back to at the end. It must be in the Scene List.
	public string mapSceneName = "MapScene";

	// How much each member heals: this percent of their max HP (rounded up).
	[Range(0, 100)] public int healPercent = 30;

	public List<RestConversation> conversations = new List<RestConversation>();

	[Header("Text")]
	public string titleText = "휴식처";
	public string continueHint = "▶ 클릭하여 계속";
	public string backHint = "▶ 클릭하여 지도로";
	public string healName = "휴식";
	public string healText = "파티가 휴식을 취했습니다. (최대 HP의 {0}% 회복)";

	[Header("Look")]
	public int fontSize = 34;
	public float pictureSize = 360f;
	public Color backgroundColor = new Color(0.08f, 0.08f, 0.12f, 1f);
	public Color boxColor = new Color(0.12f, 0.12f, 0.18f, 0.95f);
	public Color nameColor = new Color(1f, 0.85f, 0.4f);
	public Color dimColor = new Color(0.35f, 0.35f, 0.4f);
	public Color healTextColor = new Color(0.55f, 0.95f, 0.7f);

	// ---------- PRIVATE ----------
	private Font activeFont;
	private GameObject panelRoot;          // everything we built
	private List<GameObject> party;        // the party prefabs, in party order
	private List<GameObject> cast;         // who plays each speaker (null = no conversation)
	private RestConversation conversation; // the one being played, or null
	private int lineIndex;                 // which line is showing
	private string healResult;             // the heal page's text, once healed
	private System.Action onDone;

	// Start() runs once when the scene opens: show the room for the run's
	// party, and go back to the map when the player is done.
	void Start()
	{
		Show(RunMemory.PartyPrefabs(partyData), () =>
		{
			RunMemory.LeaveRest(); // the rest is over (saved)
			SceneManager.LoadScene(mapSceneName);
		});
	}

	// Shows the rest room.
	//   party = the party prefabs, in party order (empty entries are skipped)
	//   done  = called once the player clicks back to the map
	public void Show(List<GameObject> party, System.Action done)
	{
		// The same members, in the same order, as RunMemory counts them.
		this.party = party.FindAll(p => p != null && p.GetComponent<Unit>() != null);
		onDone = done;
		activeFont = UIBuilder.FontOrDefault(font);
		healResult = null;
		lineIndex = 0;

		PickConversation();

		// No conversation (or an empty one): straight to healing.
		if (conversation == null || conversation.lines.Count == 0)
			Heal();

		Rebuild();
	}

	// ---------- WHAT HAPPENS ----------

	// Picks a random conversation that fits the party, preferring unseen ones.
	void PickConversation()
	{
		conversation = null;
		cast = null;

		List<RestConversation> fitting = conversations.FindAll(c => c != null && c.Cast(party) != null);
		List<RestConversation> unseen = fitting.FindAll(c => !RunMemory.HasSeen(c));
		List<RestConversation> choices = unseen.Count > 0 ? unseen : fitting;

		if (choices.Count == 0)
			return;

		conversation = choices[Random.Range(0, choices.Count)];
		cast = conversation.Cast(party);
		RunMemory.MarkSeen(conversation);
	}

	// Heals every member by healPercent of their max HP (never above max) and
	// writes the result, like "애니마 10 → 15".
	void Heal()
	{
		List<int> newHP = new List<int>();
		List<string> results = new List<string>();

		for (int i = 0; i < party.Count; i++)
		{
			Unit unit = party[i].GetComponent<Unit>();

			// Max HP includes artifact bonuses, like on the map.
			int maxHP = unit.maxHP + RunMemory.MaxHPBonus(i);

			int hp;
			if (!RunMemory.TryGetPartyHP(i, out hp))
				hp = maxHP; // no battle won yet = full HP
			hp = Mathf.Min(hp, maxHP);

			// Mathf.CeilToInt rounds UP, so even a small heal gives at least 1.
			int amount = Mathf.CeilToInt(maxHP * healPercent / 100f);
			int healed = Mathf.Min(maxHP, hp + amount);

			newHP.Add(healed);
			results.Add(unit.unitName + " " + hp + " → " + healed);
		}

		RunMemory.SetPartyHP(newHP);

		// The rest is used up the moment the party heals: if the game closes
		// now, 이어하기 goes back to the map instead of healing a second time.
		RunMemory.LeaveRest();
		healResult = string.Format(healText, healPercent) + "\n" + string.Join("    ", results);
	}

	// A click on the box: the next line, then the heal, then back to the map.
	void Advance()
	{
		if (healResult != null)
		{
			Close();
			return;
		}

		lineIndex++;
		if (lineIndex >= conversation.lines.Count)
			Heal();

		Rebuild();
	}

	void Close()
	{
		if (panelRoot != null)
			Destroy(panelRoot);

		if (onDone != null)
			onDone();
	}

	// ---------- BUILDING THE SCREEN ----------

	// Throws the old panel away and builds it again for the current line.
	void Rebuild()
	{
		if (panelRoot != null)
			Destroy(panelRoot);

		Image background = UIBuilder.CreateImage(UIBuilder.FindCanvasRoot(this), "RestRoom", backgroundColor);
		panelRoot = background.gameObject;
		panelRoot.transform.SetAsLastSibling(); // drawn on top of the map
		RectTransform root = background.rectTransform;
		UIBuilder.Fill(root);

		Text title = UIBuilder.CreateText(root, "Title", titleText, activeFont, fontSize + 10);
		UIBuilder.PlaceAt(title.rectTransform, new Vector2(0f, 460f), new Vector2(1600f, 90f));

		// Who is talking now: a position in the cast, or -1 (narrator / heal page).
		int speaking = -1;
		RestConversation.Line line = null;
		if (healResult == null)
		{
			line = conversation.lines[lineIndex];
			speaking = line.speaker - 1;
		}

		// The pictures: the cast if there is a conversation, otherwise the party.
		List<GameObject> shown = cast != null ? cast : party;
		for (int i = 0; i < shown.Count; i++)
		{
			float x = (i - (shown.Count - 1) / 2f) * (pictureSize + 60f);
			// On the heal page everyone is lit up.
			bool lit = healResult != null || i == speaking;
			CreatePicture(root, shown[i], new Vector2(x, 80f), lit);
		}

		// The box at the bottom: the whole box is a button that advances.
		Button box = UIBuilder.CreateButton(root, "Box", boxColor, Advance);
		UIBuilder.PlaceAt((RectTransform)box.transform, new Vector2(0f, -360f), new Vector2(1500f, 280f));
		RectTransform boxRect = (RectTransform)box.transform;

		string speakerName;
		string text;
		if (healResult != null)
		{
			speakerName = healName;
			text = healResult;
		}
		else
		{
			speakerName = SpeakerName(speaking);
			text = FillInNames(line.text);
		}

		Text nameText = UIBuilder.CreateText(boxRect, "Name", speakerName, activeFont, fontSize + 4);
		nameText.alignment = TextAnchor.UpperLeft;
		nameText.fontStyle = FontStyle.Bold;
		nameText.color = nameColor;
		UIBuilder.Stretch(nameText.rectTransform, new Vector2(40f, 200f), new Vector2(-40f, -20f));

		Text lineText = UIBuilder.CreateText(boxRect, "Line", text, activeFont, fontSize);
		lineText.alignment = TextAnchor.UpperLeft;
		lineText.horizontalOverflow = HorizontalWrapMode.Wrap;
		lineText.color = healResult != null ? healTextColor : Color.white;
		UIBuilder.Stretch(lineText.rectTransform, new Vector2(40f, 50f), new Vector2(-40f, -80f));

		Text hint = UIBuilder.CreateText(boxRect, "Hint", healResult != null ? backHint : continueHint,
			activeFont, fontSize - 10);
		hint.alignment = TextAnchor.LowerRight;
		hint.color = dimColor + new Color(0.3f, 0.3f, 0.3f, 0f);
		UIBuilder.Stretch(hint.rectTransform, new Vector2(40f, 15f), new Vector2(-30f, -15f));
	}

	// One character's picture (the sprite on their prefab). Dimmed unless lit.
	void CreatePicture(RectTransform parent, GameObject character, Vector2 position, bool lit)
	{
		SpriteRenderer spriteRenderer = character.GetComponentInChildren<SpriteRenderer>(true);
		Sprite sprite = spriteRenderer != null ? spriteRenderer.sprite : null;

		Image picture = UIBuilder.CreateImage(parent, "Picture", lit ? Color.white : dimColor);
		picture.sprite = sprite;
		picture.preserveAspect = true;
		picture.raycastTarget = false;

		// The speaker is drawn a little bigger.
		float size = lit ? pictureSize * 1.1f : pictureSize;
		UIBuilder.PlaceAt(picture.rectTransform, position, new Vector2(size, size));
	}

	// The name of the cast member at "index", or "" for the narrator.
	string SpeakerName(int index)
	{
		if (cast == null || index < 0 || index >= cast.Count)
			return "";

		return cast[index].GetComponent<Unit>().unitName;
	}

	// Replaces {1}, {2}, {3}... in a line with the speakers' names.
	string FillInNames(string text)
	{
		if (cast == null)
			return text;

		for (int i = 0; i < cast.Count; i++)
			text = text.Replace("{" + (i + 1) + "}", SpeakerName(i));

		return text;
	}
}
