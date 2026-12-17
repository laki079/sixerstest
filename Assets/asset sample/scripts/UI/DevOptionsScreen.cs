using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// WHAT THIS FILE IS
// DEV ONLY (remove before release). The DEVELOPER OPTIONS screen, in its own
// scene (DevOptionsScene), opened by the "[개발] 개발자 옵션" button on the
// main menu. Separate from the player's 설정 (OptionsScreen).
//   LEFT:  전투 버튼 - which "[개발]" buttons show in battle (즉시 승리,
//          턴 넘기기, 패 채우기). Stored in GameSettings.
//   LEFT, below: 유물 - the selected member's artifacts: "+ 유물 추가" opens a
//          list of every artifact nobody holds yet; clicking a held one
//          takes it away. Kept for the whole run (RunMemory, saved).
//   RIGHT: 카드 편집 - change the decks of the run's party directly: pick a
//          member (the tabs also pick whose artifacts show on the left), then
//          for each card change its number (< >), click its effect to pick a
//          new one from a list ("공격" = no effect), delete it, or add a card.
//          "덱 되돌리기" goes back to the member's normal deck (preset + the
//          effects won during the run). Every change is kept for the WHOLE
//          run and saved (see RunMemory's dev-edited decks).
// Page 2, 테스트 전투: up to 3 enemies (which one, max HP, behavior, deck), then
// "전투 시작" fights them in the test battle scene (see TestBattleMemory).
// The card editor needs a run: if one is saved but not loaded yet, it is
// loaded here first. With no run, only the left side works.
//
// SETUP IN THE EDITOR
//   - Make a new scene "DevOptionsScene" with a Canvas (GameObject > UI > Canvas;
//     Canvas Scaler: Scale With Screen Size, 1920 x 1080). Unity adds an
//     EventSystem too.
//   - Add THIS component to the Canvas object. Drag in your Korean font, and
//     fill in Party Data, Map and Reward Pool (the same as on the main menu).
//   - Add the scene to File > Build Profiles > Scene List.
// The whole screen is built by code, and built again after every click.
// =====================================================================
public class DevOptionsScreen : MonoBehaviour
{
	public Font font;

	// The main menu scene, opened by 뒤로.
	public string menuSceneName = "MainMenu";

	[Header("For the card editor")]
	// Used to load a saved run, and to list every effect (the Reward Pool's,
	// the Enemy Setups' rewards and the characters' own Deck Presets').
	public PartyData partyData;
	public MapData map;
	public RewardPool rewardPool;

	// The most cards one deck may have (so the list fits on the screen).
	public int maxCards = 10;

	// The lowest and highest number a card may have.
	public int minNumber = 0;
	public int maxNumber = 20;

	[Header("Test battle")]
	// The battle scene for test battles: a COPY of the battle scene (SampleScene).
	// It must be in the Scene List. (Typing "SampleScene" here also works.)
	public string testBattleSceneName = "TestBattleScene";

	// Extra enemies and behaviors to offer, on top of the ones found in the
	// Map's Enemy Setups. Optional.
	public List<GameObject> testEnemyPrefabs = new List<GameObject>();
	public List<EnemyBehavior> testBehaviors = new List<EnemyBehavior>();

	// The most cards a test enemy's deck may have (so it fits in its column).
	public int maxEnemyCards = 8;

	[Header("Look")]
	public int fontSize = 28;
	public float rowHeight = 56f;
	public Color backgroundColor = new Color(0.12f, 0.1f, 0.14f, 1f);
	public Color headerColor = new Color(1f, 0.6f, 0.5f);
	public Color textColor = new Color(0.92f, 0.92f, 0.95f);
	public Color buttonColor = new Color(0.85f, 0.85f, 0.9f);
	public Color selectedColor = new Color(1f, 0.85f, 0.4f);
	public Color dangerColor = new Color(0.95f, 0.55f, 0.5f);
	public Color disabledColor = new Color(0.45f, 0.45f, 0.5f);
	public Color buttonTextColor = new Color(0.12f, 0.1f, 0.08f);

	// ---------- PRIVATE ----------
	private Font activeFont;
	private RectTransform canvasRect;
	private GameObject screenRoot;                         // everything we built
	private List<CardEffect> effects = new List<CardEffect>(); // every effect, by name
	private List<Artifact> allArtifacts = new List<Artifact>(); // every artifact, by name
	private GameObject picker;                             // the pick-from-a-list box, while open
	private int memberIndex = 0;                           // whose deck is shown
	private string message = "";
	private int page = 0;                                  // 0 = 카드 · 유물, 1 = 테스트 전투
	private List<GameObject> enemyChoices = new List<GameObject>();   // for the test enemy lists
	private List<EnemyBehavior> behaviorChoices = new List<EnemyBehavior>();

	void Start()
	{
		activeFont = UIBuilder.FontOrDefault(font);
		canvasRect = UIBuilder.FindCanvasRoot(this);

		if (canvasRect == null)
		{
			Debug.LogError("DevOptionsScreen: no Canvas found. Add one (GameObject > UI > Canvas).");
			return;
		}

		if (font == null)
			Debug.LogWarning("DevOptionsScreen: no Font assigned. Unity's built-in font has no Korean letters, so the text will be blank.");

		SaveLookup lookup = new SaveLookup(partyData, map, rewardPool);

		// A run saved but not loaded yet (the game was just started): load it,
		// so its decks can be edited. (Changes are saved straight back.)
		if (!RunMemory.HasChosenParty)
		{
			RunSaveData data = SaveSystem.Load();
			if (data != null)
				RunMemory.Restore(data, map, lookup);
		}

		// Every effect and artifact the game knows, sorted by name, for the lists.
		effects = new List<CardEffect>(lookup.effects.Values);
		effects.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName));
		allArtifacts = new List<Artifact>(lookup.artifacts.Values);
		allArtifacts.Sort((a, b) => string.Compare(a.artifactName, b.artifactName));

		CollectTestChoices();

		// Coming back from a test battle: show the test page again, and the
		// test is over (so the next battle is a normal one).
		page = TestBattleMemory.Active ? 1 : 0;
		TestBattleMemory.Active = false;

		Rebuild();
	}

	// Every enemy prefab and behavior for the test battle lists: the ones in the
	// Map's Enemy Setups plus the extra lists above. The enemies' own deck
	// effects are added to the effect list too.
	void CollectTestChoices()
	{
		enemyChoices.Clear();
		behaviorChoices.Clear();

		List<GameObject> prefabs = new List<GameObject>(testEnemyPrefabs);
		List<DeckPreset> decks = new List<DeckPreset>();
		behaviorChoices.AddRange(testBehaviors);

		if (map != null)
		{
			foreach (MapNode node in map.nodes)
			{
				if (node.enemySetup == null)
					continue;

				foreach (EnemySetupEntry entry in node.enemySetup.enemies)
				{
					prefabs.Add(entry.prefab);
					decks.Add(entry.deckPreset);
					behaviorChoices.Add(entry.enemyBehavior);
				}
			}
		}

		foreach (GameObject prefab in prefabs)
		{
			Unit unit = prefab != null ? prefab.GetComponent<Unit>() : null;
			if (unit == null || enemyChoices.Contains(prefab))
				continue;

			enemyChoices.Add(prefab);
			decks.Add(unit.deckPreset);
			behaviorChoices.Add(unit.enemyBehavior);
		}

		// No empty entries, no repeats.
		behaviorChoices.RemoveAll(b => b == null);
		behaviorChoices = new List<EnemyBehavior>(new HashSet<EnemyBehavior>(behaviorChoices));
		behaviorChoices.Sort((a, b) => string.Compare(a.name, b.name));

		foreach (DeckPreset deck in decks)
		{
			if (deck == null)
				continue;
			foreach (Card card in deck.effectCards)
			{
				if (card.effect != null && !effects.Contains(card.effect))
					effects.Add(card.effect);
			}
		}
		effects.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName));
	}

	// ---------- BUILDING THE SCREEN ----------

	void Rebuild()
	{
		if (screenRoot != null)
			Destroy(screenRoot);

		Image background = UIBuilder.CreateImage(canvasRect, "DevOptions", backgroundColor);
		UIBuilder.Fill(background.rectTransform);
		screenRoot = background.gameObject;
		RectTransform root = background.rectTransform;

		Text title = UIBuilder.CreateText(root, "Title", "[개발] 개발자 옵션", activeFont, fontSize + 30);
		title.color = headerColor;
		UIBuilder.PlaceAt(title.rectTransform, new Vector2(0f, 485f), new Vector2(1600f, 80f));

		// The page tabs.
		CreateButton(root, "카드 · 유물", page == 0 ? selectedColor : buttonColor,
			new Vector2(-150f, 412f), new Vector2(280f, 50f), () => { page = 0; message = ""; Rebuild(); });
		CreateButton(root, "테스트 전투", page == 1 ? selectedColor : buttonColor,
			new Vector2(150f, 412f), new Vector2(280f, 50f), () => { page = 1; message = ""; Rebuild(); });

		if (page == 0)
		{
			BuildBattleButtonsColumn(root);
			BuildArtifactSection(root);
			BuildCardEditor(root);
		}
		else
		{
			BuildTestBattlePage(root);
		}

		Text messageLine = UIBuilder.CreateText(root, "Message", message, activeFont, fontSize - 2);
		messageLine.color = selectedColor;
		UIBuilder.PlaceAt(messageLine.rectTransform, new Vector2(0f, -400f), new Vector2(1600f, 50f));

		CreateButton(root, "뒤로", buttonColor, new Vector2(0f, -470f), new Vector2(300f, 70f),
			() => SceneManager.LoadScene(menuSceneName));
	}

	// ---------- THE TEST BATTLE PAGE ----------

	// Three columns, one per enemy slot, and "전투 시작" at the bottom.
	void BuildTestBattlePage(RectTransform root)
	{
		for (int s = 0; s < TestBattleMemory.MaxEnemies; s++)
			BuildEnemyColumn(root, s, (s - 1) * 620f);

		string partyNote = RunMemory.HasChosenParty
			? "파티: 진행 중인 모험의 파티 (편집된 덱 · 유물 포함, 체력 가득)"
			: "파티: 기본 파티 (진행 중인 모험 없음)";
		Text note = UIBuilder.CreateText(root, "PartyNote", partyNote, activeFont, fontSize - 8);
		note.color = disabledColor;
		UIBuilder.PlaceAt(note.rectTransform, new Vector2(0f, -360f), new Vector2(1600f, 40f));

		bool ready = TestBattleMemory.Enemies().Count > 0;
		CreateButton(root, "전투 시작", ready ? new Color(0.6f, 0.95f, 0.6f) : disabledColor,
			new Vector2(380f, -470f), new Vector2(300f, 70f), StartTestBattle);
	}

	// One enemy slot: which enemy, its max HP, its behavior and its deck.
	void BuildEnemyColumn(RectTransform root, int s, float x)
	{
		float y = 330f;
		TestEnemy test = TestBattleMemory.slots[s];
		Unit unit = (test != null && test.prefab != null) ? test.prefab.GetComponent<Unit>() : null;

		AddHeader(root, "적 " + (s + 1), x, y, 560f);
		y -= 60f;

		// Which enemy: a button that opens the list ("없음" = an empty slot).
		string enemyLabel = unit != null ? unit.unitName + " (" + test.prefab.name + ")" : "(없음)";
		CreateButton(root, enemyLabel, unit != null ? selectedColor : buttonColor,
			new Vector2(x, y), new Vector2(520f, 50f), () =>
			{
				List<string> labels = new List<string> { "(없음)" };
				List<Color> colors = new List<Color> { disabledColor };
				foreach (GameObject prefab in enemyChoices)
				{
					labels.Add(prefab.GetComponent<Unit>().unitName + " (" + prefab.name + ")");
					colors.Add(buttonColor);
				}

				ShowPicker("적 " + (s + 1) + " 선택", labels, colors, picked =>
				{
					TestBattleMemory.slots[s] = picked == 0 ? null : new TestEnemy { prefab = enemyChoices[picked - 1] };
					message = "";
					Rebuild();
				});
			});
		y -= 60f;

		if (unit == null)
			return;

		// Max HP: << < value > >> (10 and 1 at a time). 0 in memory = the prefab's own.
		int hp = test.maxHP > 0 ? test.maxHP : unit.maxHP;
		AddLabelText(root, "최대 HP", x - 200f, y, 160f);
		CreateButton(root, "<<", buttonColor, new Vector2(x - 70f, y), new Vector2(56f, 46f), () => ChangeHP(test, hp, -10));
		CreateButton(root, "<", buttonColor, new Vector2(x - 8f, y), new Vector2(50f, 46f), () => ChangeHP(test, hp, -1));
		Text hpText = UIBuilder.CreateText(root, "HP " + s, hp.ToString(), activeFont, fontSize);
		hpText.color = test.maxHP > 0 ? selectedColor : textColor;
		UIBuilder.PlaceAt(hpText.rectTransform, new Vector2(x + 75f, y), new Vector2(110f, 50f));
		CreateButton(root, ">", buttonColor, new Vector2(x + 158f, y), new Vector2(50f, 46f), () => ChangeHP(test, hp, 1));
		CreateButton(root, ">>", buttonColor, new Vector2(x + 220f, y), new Vector2(56f, 46f), () => ChangeHP(test, hp, 10));
		y -= 56f;

		// Behavior: a button that opens the list ("기본" = the prefab's own).
		AddLabelText(root, "행동", x - 200f, y, 160f);
		string behaviorLabel = test.behavior != null ? test.behavior.name
			: "기본" + (unit.enemyBehavior != null ? " (" + unit.enemyBehavior.name + ")" : "");
		CreateButton(root, behaviorLabel, test.behavior != null ? selectedColor : buttonColor,
			new Vector2(x + 80f, y), new Vector2(380f, 46f), () =>
			{
				List<string> labels = new List<string> { "기본 (프리팹)" };
				List<Color> colors = new List<Color> { buttonColor };
				foreach (EnemyBehavior b in behaviorChoices)
				{
					labels.Add(b.name);
					colors.Add(buttonColor);
				}

				ShowPicker("적 " + (s + 1) + "의 행동 선택", labels, colors, picked =>
				{
					test.behavior = picked == 0 ? null : behaviorChoices[picked - 1];
					Rebuild();
				});
			});
		y -= 60f;

		// The deck: its own copy once edited; until then the prefab's deck.
		List<Card> deck = test.deck != null ? CopyCards(test.deck) : unit.BuildFrames();

		CreateButton(root, "+ 카드 추가", deck.Count < maxEnemyCards ? buttonColor : disabledColor,
			new Vector2(x - 170f, y), new Vector2(200f, 46f), () =>
			{
				if (deck.Count >= maxEnemyCards)
					return;
				deck.Add(new Card(1));
				test.deck = deck;
				Rebuild();
			});
		CreateButton(root, "덱 되돌리기", test.deck != null ? dangerColor : disabledColor,
			new Vector2(x + 45f, y), new Vector2(200f, 46f), () =>
			{
				test.deck = null;
				Rebuild();
			});
		Text count = UIBuilder.CreateText(root, "Count " + s, deck.Count + "장", activeFont, fontSize - 4);
		count.color = test.deck != null ? selectedColor : disabledColor;
		UIBuilder.PlaceAt(count.rectTransform, new Vector2(x + 215f, y), new Vector2(100f, 46f));
		y -= 56f;

		for (int i = 0; i < deck.Count && i < maxEnemyCards; i++)
		{
			AddEnemyCardRow(root, test, deck, i, x, y);
			y -= 50f;
		}
	}

	// One enemy card: "< 5 >  [effect]  삭제".
	void AddEnemyCardRow(RectTransform root, TestEnemy test, List<Card> deck, int i, float x, float y)
	{
		Card card = deck[i];
		Vector2 arrow = new Vector2(46f, 42f);

		CreateButton(root, "<", buttonColor, new Vector2(x - 250f, y), arrow, () =>
		{
			card.number = Mathf.Max(minNumber, card.number - 1);
			test.deck = deck;
			Rebuild();
		});
		Text number = UIBuilder.CreateText(root, "ENumber " + i, card.number.ToString(), activeFont, fontSize);
		number.color = textColor;
		UIBuilder.PlaceAt(number.rectTransform, new Vector2(x - 195f, y), new Vector2(60f, 46f));
		CreateButton(root, ">", buttonColor, new Vector2(x - 140f, y), arrow, () =>
		{
			card.number = Mathf.Min(maxNumber, card.number + 1);
			test.deck = deck;
			Rebuild();
		});

		string effectName = card.effect != null ? card.effect.DisplayName : "공격";
		CreateButton(root, effectName, EffectColor(card.effect), new Vector2(x + 50f, y), new Vector2(260f, 42f), () =>
		{
			List<string> labels = new List<string> { "공격" };
			List<Color> colors = new List<Color> { buttonColor };
			foreach (CardEffect e in effects)
			{
				labels.Add(e.DisplayName);
				colors.Add(EffectColor(e));
			}

			ShowPicker("적 카드의 효과 선택", labels, colors, picked =>
			{
				card.effect = picked == 0 ? null : effects[picked - 1];
				test.deck = deck;
				Rebuild();
			});
		});

		bool canDelete = deck.Count > 1;
		CreateButton(root, "삭제", canDelete ? dangerColor : disabledColor, new Vector2(x + 230f, y), new Vector2(90f, 42f), () =>
		{
			if (deck.Count <= 1)
				return;
			deck.RemoveAt(i);
			test.deck = deck;
			Rebuild();
		});
	}

	// Changes a test enemy's max HP by "step" (never below 1, never above 9999).
	void ChangeHP(TestEnemy test, int current, int step)
	{
		test.maxHP = Mathf.Clamp(current + step, 1, 9999);
		Rebuild();
	}

	// A plain left-aligned label.
	void AddLabelText(RectTransform root, string text, float x, float y, float width)
	{
		Text label = UIBuilder.CreateText(root, "Label " + text, text, activeFont, fontSize - 2);
		label.color = textColor;
		label.alignment = TextAnchor.MiddleLeft;
		UIBuilder.PlaceAt(label.rectTransform, new Vector2(x, y), new Vector2(width, 46f));
	}

	static List<Card> CopyCards(List<Card> cards)
	{
		List<Card> copy = new List<Card>();
		foreach (Card card in cards)
			copy.Add(new Card(card.number, card.effect));
		return copy;
	}

	// "전투 시작": fight the enemies set up above in the test battle scene.
	void StartTestBattle()
	{
		if (TestBattleMemory.Enemies().Count == 0)
		{
			message = "적을 한 명 이상 고르세요";
			Rebuild();
			return;
		}

		TestBattleMemory.Active = true;
		SceneManager.LoadScene(testBattleSceneName);
	}

	// LEFT: switch each battle dev button on or off.
	void BuildBattleButtonsColumn(RectTransform root)
	{
		float x = -680f;
		float y = 340f;

		AddHeader(root, "전투 버튼", x, y, 440f);
		y -= rowHeight + 6f;

		AddToggle(root, "즉시 승리", GameSettings.DevWinButton, x, y,
			() => GameSettings.DevWinButton = !GameSettings.DevWinButton);
		y -= rowHeight + 4f;

		AddToggle(root, "턴 넘기기", GameSettings.DevSkipButton, x, y,
			() => GameSettings.DevSkipButton = !GameSettings.DevSkipButton);
		y -= rowHeight + 4f;

		AddToggle(root, "패 채우기", GameSettings.DevRefillButton, x, y,
			() => GameSettings.DevRefillButton = !GameSettings.DevRefillButton);
		y -= rowHeight - 6f;

		Text note = UIBuilder.CreateText(root, "Note",
			"(Battle System의 체크박스도 켜져 있어야 보입니다)", activeFont, fontSize - 10);
		note.color = disabledColor;
		UIBuilder.PlaceAt(note.rectTransform, new Vector2(x, y), new Vector2(440f, 36f));
		y -= 56f;

		// Balance: how much of every shield is lost at each round end.
		AddShieldDecayRow(root, x, y);
		y -= rowHeight + 4f;

		// Show every enemy's card and target at the start of each round.
		AddToggle(root, "적 의도 표시", GameSettings.ShowEnemyIntent, x, y,
			() => GameSettings.ShowEnemyIntent = !GameSettings.ShowEnemyIntent);
	}

	// "방어막 감소   <  50%  >": 10% per click, 0% (never shrink) to 100%
	// (gone every round).
	void AddShieldDecayRow(RectTransform root, float x, float y)
	{
		int percent = GameSettings.ShieldDecayPercent;

		Text name = UIBuilder.CreateText(root, "ShieldDecay", "방어막 감소", activeFont, fontSize);
		name.color = textColor;
		name.alignment = TextAnchor.MiddleLeft;
		UIBuilder.PlaceAt(name.rectTransform, new Vector2(x - 80f, y), new Vector2(280f, rowHeight));

		Vector2 arrow = new Vector2(46f, rowHeight - 10f);
		CreateButton(root, "<", buttonColor, new Vector2(x + 60f, y), arrow, () =>
		{
			GameSettings.ShieldDecayPercent = percent - 10;
			message = "라운드가 끝날 때 방어막이 " + GameSettings.ShieldDecayPercent + "% 줄어듭니다";
			Rebuild();
		});

		Text value = UIBuilder.CreateText(root, "ShieldDecayValue", percent + "%", activeFont, fontSize);
		value.color = selectedColor;
		UIBuilder.PlaceAt(value.rectTransform, new Vector2(x + 140f, y), new Vector2(100f, rowHeight));

		CreateButton(root, ">", buttonColor, new Vector2(x + 220f, y), arrow, () =>
		{
			GameSettings.ShieldDecayPercent = percent + 10;
			message = "라운드가 끝날 때 방어막이 " + GameSettings.ShieldDecayPercent + "% 줄어듭니다";
			Rebuild();
		});
	}

	// RIGHT: the card editor.
	void BuildCardEditor(RectTransform root)
	{
		float left = -360f;   // the editor's left edge
		float y = 340f;

		AddHeader(root, "카드 편집 (모험 전체에 유지)", left + 400f, y, 800f);
		y -= rowHeight + 10f;

		List<GameObject> party = RunMemory.HasChosenParty ? RunMemory.PartyPrefabs(partyData) : null;
		if (party == null || party.Count == 0 || partyData == null)
		{
			Text none = UIBuilder.CreateText(root, "NoRun",
				partyData == null ? "Party Data가 비어 있습니다 (Inspector)" : "진행 중인 모험이 없습니다",
				activeFont, fontSize);
			none.color = disabledColor;
			UIBuilder.PlaceAt(none.rectTransform, new Vector2(left + 400f, y), new Vector2(800f, rowHeight));
			return;
		}

		memberIndex = Mathf.Clamp(memberIndex, 0, party.Count - 1);

		// The member tabs: click one to show their deck.
		for (int i = 0; i < party.Count; i++)
		{
			Unit unit = party[i] != null ? party[i].GetComponent<Unit>() : null;
			string name = unit != null ? unit.unitName : "?";
			int index = i; // a copy, so each click remembers its own member
			CreateButton(root, name, i == memberIndex ? selectedColor : buttonColor,
				new Vector2(left + 110f + i * 230f, y), new Vector2(210f, rowHeight),
				() => { memberIndex = index; message = ""; Rebuild(); });
		}
		y -= rowHeight + 14f;

		Unit member = party[memberIndex] != null ? party[memberIndex].GetComponent<Unit>() : null;
		if (member == null)
			return;

		List<Card> deck = RunMemory.CurrentDeckOf(memberIndex, member);
		bool edited = RunMemory.DeckOverrideOf(memberIndex) != null;

		// The deck's buttons: add a card, and go back to the normal deck.
		CreateButton(root, "+ 카드 추가", deck.Count < maxCards ? buttonColor : disabledColor,
			new Vector2(left + 110f, y), new Vector2(210f, rowHeight), () =>
			{
				if (deck.Count >= maxCards)
					return;
				deck.Add(new Card(1));
				SaveDeck(deck, "카드를 추가했습니다");
			});

		CreateButton(root, "덱 되돌리기", edited ? dangerColor : disabledColor,
			new Vector2(left + 340f, y), new Vector2(210f, rowHeight), () =>
			{
				if (RunMemory.DeckOverrideOf(memberIndex) != null)
				{
					RunMemory.ClearDeckOverride(memberIndex);
					message = member.unitName + "의 덱을 원래대로 되돌렸습니다";
					Rebuild();
				}
			});

		Text status = UIBuilder.CreateText(root, "Status",
			(edited ? "편집된 덱" : "기본 덱") + " · " + deck.Count + "장", activeFont, fontSize - 4);
		status.color = edited ? selectedColor : disabledColor;
		status.alignment = TextAnchor.MiddleLeft;
		UIBuilder.PlaceAt(status.rectTransform, new Vector2(left + 680f, y), new Vector2(400f, rowHeight));
		y -= rowHeight + 14f;

		// One row per card.
		for (int i = 0; i < deck.Count; i++)
		{
			AddCardRow(root, deck, i, left, y);
			y -= rowHeight;
		}
	}

	// One card: "1.  < 7 >   < 치료 >   삭제".
	void AddCardRow(RectTransform root, List<Card> deck, int i, float left, float y)
	{
		Card card = deck[i];
		Vector2 arrow = new Vector2(50f, 46f);

		Text index = UIBuilder.CreateText(root, "Index " + i, (i + 1) + ".", activeFont, fontSize - 2);
		index.color = disabledColor;
		UIBuilder.PlaceAt(index.rectTransform, new Vector2(left + 20f, y), new Vector2(60f, rowHeight));

		// The number.
		CreateButton(root, "<", buttonColor, new Vector2(left + 90f, y), arrow, () =>
		{
			card.number = Mathf.Max(minNumber, card.number - 1);
			SaveDeck(deck, "");
		});
		Text number = UIBuilder.CreateText(root, "Number " + i, card.number.ToString(), activeFont, fontSize + 2);
		number.color = textColor;
		UIBuilder.PlaceAt(number.rectTransform, new Vector2(left + 160f, y), new Vector2(80f, rowHeight));
		CreateButton(root, ">", buttonColor, new Vector2(left + 230f, y), arrow, () =>
		{
			card.number = Mathf.Min(maxNumber, card.number + 1);
			SaveDeck(deck, "");
		});

		// The effect: a button in the effect's color with its name. Clicking it
		// opens a list of "공격" (no effect) and every effect to pick from.
		string effectName = card.effect != null ? card.effect.DisplayName : "공격";
		CreateButton(root, effectName, EffectColor(card.effect),
			new Vector2(left + 510f, y), new Vector2(420f, 46f), () =>
			{
				List<string> labels = new List<string> { "공격" };
				List<Color> colors = new List<Color> { buttonColor };
				foreach (CardEffect e in effects)
				{
					labels.Add(e.DisplayName);
					colors.Add(EffectColor(e));
				}

				ShowPicker((i + 1) + "번 카드의 효과 선택", labels, colors, picked =>
				{
					card.effect = picked == 0 ? null : effects[picked - 1];
					SaveDeck(deck, "");
				});
			});

		// Delete (a deck keeps at least one card).
		bool canDelete = deck.Count > 1;
		CreateButton(root, "삭제", canDelete ? dangerColor : disabledColor,
			new Vector2(left + 830f, y), new Vector2(130f, 46f), () =>
			{
				if (deck.Count <= 1)
					return;
				deck.RemoveAt(i);
				SaveDeck(deck, "카드를 삭제했습니다");
			});
	}

	// ---------- CHANGES ----------

	// Stores the changed deck for the whole run (and the save), then redraws.
	void SaveDeck(List<Card> deck, string newMessage)
	{
		RunMemory.SetDeckOverride(memberIndex, deck);
		message = newMessage;
		Rebuild();
	}

	// An effect's own color for its button, or the plain button color for an
	// attack (or an effect with a see-through color).
	Color EffectColor(CardEffect effect)
	{
		if (effect == null || effect.color.a <= 0f)
			return buttonColor;

		Color c = effect.color;
		c.a = 1f;
		return c;
	}

	// ---------- THE ARTIFACTS (left, under the battle buttons) ----------

	// The selected member's artifacts: "+ 유물 추가" opens a list of every
	// artifact nobody has yet; clicking a held artifact takes it away again.
	void BuildArtifactSection(RectTransform root)
	{
		float x = -680f;
		float y = -70f; // under the battle settings (적 의도 is the last one)

		List<GameObject> party = RunMemory.HasChosenParty ? RunMemory.PartyPrefabs(partyData) : null;
		if (party == null || party.Count == 0)
			return;

		memberIndex = Mathf.Clamp(memberIndex, 0, party.Count - 1);
		Unit member = party[memberIndex] != null ? party[memberIndex].GetComponent<Unit>() : null;
		string memberName = member != null ? member.unitName : "?";

		AddHeader(root, "유물 (" + memberName + ")", x, y, 440f);
		y -= rowHeight + 6f;

		// Artifacts nobody owns yet (each artifact is held by one member at most).
		List<Artifact> free = allArtifacts.FindAll(a => !RunMemory.Owns(a));

		CreateButton(root, "+ 유물 추가", free.Count > 0 ? buttonColor : disabledColor,
			new Vector2(x, y), new Vector2(300f, 50f), () =>
			{
				if (free.Count == 0)
					return;

				List<string> labels = new List<string>();
				List<Color> colors = new List<Color>();
				foreach (Artifact a in free)
				{
					labels.Add(a.artifactName);
					colors.Add(buttonColor);
				}

				ShowPicker(memberName + "에게 줄 유물 선택", labels, colors, picked =>
				{
					RunMemory.GiveArtifact(memberIndex, free[picked]);
					message = memberName + "에게 '" + free[picked].artifactName + "'을(를) 주었습니다";
					Rebuild();
				});
			});
		y -= 60f;

		// The held artifacts, one button each (click = take it away).
		List<Artifact> held = new List<Artifact>(RunMemory.ArtifactsOf(memberIndex));
		if (held.Count == 0)
		{
			Text none = UIBuilder.CreateText(root, "NoArtifacts", "(유물 없음)", activeFont, fontSize - 6);
			none.color = disabledColor;
			UIBuilder.PlaceAt(none.rectTransform, new Vector2(x, y), new Vector2(400f, 46f));
			return;
		}

		const int maxShown = 4; // so the list never runs into the bottom buttons
		for (int i = 0; i < held.Count && i < maxShown; i++)
		{
			Artifact artifact = held[i];
			CreateButton(root, artifact.artifactName + "  (삭제)", dangerColor, new Vector2(x, y), new Vector2(400f, 46f), () =>
			{
				RunMemory.RemoveArtifact(memberIndex, artifact);
				message = memberName + "의 '" + artifact.artifactName + "'을(를) 없앴습니다";
				Rebuild();
			});
			y -= 52f;
		}

		if (held.Count > maxShown)
		{
			Text more = UIBuilder.CreateText(root, "More", "외 " + (held.Count - maxShown) + "개", activeFont, fontSize - 6);
			more.color = disabledColor;
			UIBuilder.PlaceAt(more.rectTransform, new Vector2(x, y), new Vector2(400f, 40f));
		}
	}

	// ---------- THE PICK-FROM-A-LIST BOX ----------

	// A box on top of everything with a title and one button per choice (4 per
	// row), plus 취소. "onPick" is told the position of the clicked choice.
	void ShowPicker(string title, List<string> labels, List<Color> colors, System.Action<int> onPick)
	{
		ClosePicker();

		// A dark cover over the whole screen, so nothing behind can be clicked.
		Image cover = UIBuilder.CreateImage(canvasRect, "Picker", new Color(0f, 0f, 0f, 0.75f));
		UIBuilder.Fill(cover.rectTransform);
		cover.transform.SetAsLastSibling(); // drawn on top of everything
		picker = cover.gameObject;
		RectTransform box = cover.rectTransform;

		Text heading = UIBuilder.CreateText(box, "Title", title, activeFont, fontSize + 8);
		heading.color = headerColor;
		UIBuilder.PlaceAt(heading.rectTransform, new Vector2(0f, 420f), new Vector2(1600f, 70f));

		const int columns = 4;
		Vector2 size = new Vector2(380f, 56f);
		float gapX = 20f, gapY = 12f;
		int rows = Mathf.CeilToInt(labels.Count / (float)columns);

		for (int i = 0; i < labels.Count; i++)
		{
			int column = i % columns;
			int row = i / columns;
			float px = (column - (columns - 1) / 2f) * (size.x + gapX);
			float py = 330f - row * (size.y + gapY);

			int choice = i; // a copy, so each button remembers its own choice
			CreateButton(box, labels[i], colors[i], new Vector2(px, py), size, () =>
			{
				ClosePicker();
				onPick(choice);
			});
		}

		if (rows > 11)
			Debug.LogWarning("DevOptionsScreen: the list is too long to fit; some choices are off screen.");

		CreateButton(box, "취소", disabledColor, new Vector2(0f, -460f), new Vector2(260f, 64f), ClosePicker);
	}

	void ClosePicker()
	{
		if (picker != null)
			Destroy(picker);
		picker = null;
	}

	// ---------- SMALL PIECES ----------

	void AddHeader(RectTransform parent, string text, float x, float y, float width)
	{
		Text header = UIBuilder.CreateText(parent, "Header " + text, text, activeFont, fontSize + 6);
		header.color = headerColor;
		UIBuilder.PlaceAt(header.rectTransform, new Vector2(x, y), new Vector2(width, rowHeight));
	}

	// A name and an on/off button that flips it.
	void AddToggle(RectTransform parent, string label, bool on, float x, float y, System.Action flip)
	{
		Text name = UIBuilder.CreateText(parent, "Toggle " + label, label, activeFont, fontSize);
		name.color = textColor;
		name.alignment = TextAnchor.MiddleLeft;
		UIBuilder.PlaceAt(name.rectTransform, new Vector2(x - 80f, y), new Vector2(280f, rowHeight));

		CreateButton(parent, on ? "켜짐" : "꺼짐", on ? selectedColor : disabledColor,
			new Vector2(x + 140f, y), new Vector2(140f, rowHeight - 6f), () =>
			{
				flip();
				message = "";
				Rebuild();
			});
	}

	void CreateButton(RectTransform parent, string label, Color color, Vector2 position, Vector2 size,
		System.Action onClick)
	{
		Button button = UIBuilder.CreateButton(parent, "Button " + label, color, onClick);
		UIBuilder.PlaceAt((RectTransform)button.transform, position, size);

		Text text = UIBuilder.CreateText(button.transform, "Label", label, activeFont, fontSize - 2);
		UIBuilder.Fill(text.rectTransform);
		text.color = buttonTextColor;
	}
}
