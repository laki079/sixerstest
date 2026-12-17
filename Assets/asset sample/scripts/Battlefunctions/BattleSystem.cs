using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// THE BIG PICTURE: how one battle works
//
//   1. SETUP      Spawn every unit into its slot and fill in the HUDs. In a map
//                 battle, also put in the run's placed effects, artifacts and HP.
//   2. SELECTION  Each party member, one after another, picks a card and
//                 then a target. Nothing happens yet (except FREE cards,
//                 which happen at once, see PlayEffectNow).
//   3. RESOLVE    Each enemy picks a card and a target (with its Enemy
//                 Behavior, or at random). Every card is then played out
//                 from the lowest number to the highest.
//   4. Go back to step 2, until one whole side is defeated. Then (after a
//                 map win) the reward screen, then the end screen.
//
// RULES BUILT IN
//   - A card is a FRAME: its number is its speed (lower = sooner) AND its
//     strength. An empty frame attacks for that much damage. A frame with an
//     effect (치료, 방어, 리필...) lets the effect use the strength instead.
//   - If two or more cards share a number, all of them are cancelled
//     ("whiffed"), whatever they are, even on the same team.
//   - A unit knocked out before its turn never plays its card. A card aimed
//     at a unit that is already knocked out fizzles.
//   - Shields soak up damage first. They stack and stay between rounds, but
//     lose a part (GameSettings.ShieldDecayPercent, 50%) at every round end.
// =====================================================================

// The battle can only be in one of these stages at a time.
// We check this so, for example, clicking cards during RESOLVE does nothing.
public enum BattleState { START, SELECTION, RESOLVE, WON, LOST }

// A "slot" is one spot on the battlefield: where a unit stands (station)
// and where its info panel sits (hud). You place slots by hand in the scene.
// [System.Serializable] lets Unity show this in the Inspector as a small group.
[System.Serializable]
public class BattleSlot
{
    public Transform station; // the empty object the unit gets spawned into
    public BattleHUD hud;     // the info panel for that unit

    // A slot is only usable if BOTH of its parts are filled in.
    // (This is a "property": it looks like a variable but runs a tiny check.)
    public bool IsValid { get { return station != null && hud != null; } }
}

public class BattleSystem : MonoBehaviour
{
    // ---------- PLAYER SIDE ----------
    // [Header(...)] just adds a label in the Inspector to keep it tidy.

    // Who fights. One prefab per party member. Add or remove entries to change
    // the party size (up to the number of slots below).
    [Header("Player side")]
    public List<GameObject> playerPrefabs = new List<GameObject>();
    // Where they stand. The first prefab goes in the first slot, and so on.
    public List<BattleSlot> playerSlots = new List<BattleSlot>();

    // ---------- ENEMY SIDE (same idea) ----------
    [Header("Enemy side")]
    public List<GameObject> enemyPrefabs = new List<GameObject>();
    public List<BattleSlot> enemySlots = new List<BattleSlot>();

    // Optional: the stages, in order. Each is an Enemy Setup asset (see
    // EnemySetup.cs). If this list has any setups, they are used INSTEAD of the
    // Enemy Prefabs list above: stage 1 first, then the next one after each win.
    public List<EnemySetup> stages = new List<EnemySetup>();

    // ---------- SHARED UI ----------
    [Header("Shared UI")]
    public HandDisplay handDisplay; // shows the card buttons
    public Text dialogueText;       // the main message box

    // Optional: plays the attack and clash animations. Leave empty for no animations.
    public BattleAnimator battleAnimator;

    // Optional: the panel shown when the battle ends, with a Retry button.
    // Leave empty to skip it.
    public EndScreen endScreen;

    // Optional: the panel that offers an artifact after winning a map battle.
    // Leave empty for no rewards.
    public RewardScreen rewardScreen;

    // Optional: the list of every reward the game can offer (see RewardPool).
    // If set, rewards are random from it, by rarity. Empty = each fight's own
    // Rewards / Effect Rewards lists are used (the old way).
    public RewardPool rewardPool;

    // Optional: the party shared with the Map scene (see PartyData). If you
    // assign one, its members are used INSTEAD of the Player Prefabs list above.
    // Using one asset in both scenes keeps the two scenes' parties in step.
    public PartyData partyData;

    // Optional running history of what happened. Leave empty to skip logging.
    public Text battleLogText;

    // Optional: a button that takes back the last party member's card during
    // selection. Leave empty to play without undo.
    public Button undoButton;

    // ---------- DAMAGE UP / DOWN ----------
    // How much a boosted or weakened unit's attacks are multiplied by.
    // 1.5 = 150% damage, 0.5 = 50% damage.
    [Header("Damage Up / Down")]
    public float damageUpMultiplier = 1.5f;
    public float damageDownMultiplier = 0.5f;

    // ---------- REVEALED ENEMY CARDS ----------
    // The small card shown above an enemy's panel when its card is revealed
    // (트릭스터's 간파). Size in pixels, and where it sits: its bottom-right
    // corner is this far from the panel's top-right corner.
    [Header("Revealed enemy cards")]
    public Vector2 revealedCardSize = new Vector2(70f, 100f);
    public Vector2 revealedCardOffset = new Vector2(0f, 10f);

    // The same small card above each PARTY member's panel once they have
    // picked (with "→ target"), so the player sees the whole plan at a glance.
    // Shown until the next round starts.
    public bool showPartyPicks = true;

    // ---------- STATUS ICONS ----------
    // The small icons for the effects on each unit (강화, 약화, 표식, 도발).
    // Drag in pictures if you like (the effects' icons in Decks/Effects/icons
    // fit); an empty one is a colored square with a letter.
    // Normally they sit right after the unit's NAME on its info panel (after
    // any artifact icons; their size is the panel's Status Icon Size, see
    // BattleHUD). Tick Status Icons Over Head to float them over the unit's
    // picture instead (see StatusIconRow); then the size and offset below are
    // used (in pixels; the offset moves the row from the top of the picture, y = up).
    [Header("Status icons")]
    public Sprite damageUpIcon;
    public Sprite damageDownIcon;
    public Sprite markIcon;
    public Sprite tauntIcon;
    public Sprite charmIcon;
    public bool statusIconsOverHead = false;
    public float statusIconSize = 40f;
    public Vector2 statusIconOffset = new Vector2(0f, 10f);

    // Each unit's row of status icons, made the first time it is needed.
    private Dictionary<Unit, StatusIconRow> statusRows = new Dictionary<Unit, StatusIconRow>();

    // ---------- TIMING CARD ----------
    // A card at the top-middle of the screen that shows which card number is
    // being played right now while a round plays out (see TimingCard). Drag
    // the log button into Timing Card Below so it sits right under it (empty =
    // at the top of the screen). Size and gap are in pixels.
    [Header("Timing card")]
    public bool showTimingCard = true;
    public RectTransform timingCardBelow;
    public Vector2 timingCardSize = new Vector2(80f, 105f);
    public float timingCardGap = 12f;
    public Color timingCardColor = new Color(1f, 0.93f, 0.75f);
    public string timingCardCaption = "순서";

    // The card itself, made the first time it is needed.
    private TimingCard timingCard;

    // FLOATING NUMBERS: pop up over a unit when it is hurt, healed or shielded
    // (see FloatingNumber). Rise = how far they float up, Offset = moved from
    // the middle of the unit's picture (pixels, y = up).
    [Header("Floating numbers")]
    public bool showFloatingNumbers = true;
    public int floatingNumberSize = 56;
    public float floatingNumberRise = 110f;
    public float floatingNumberTime = 1.1f;
    public Vector2 floatingNumberOffset = new Vector2(0f, 20f);
    public Color damageNumberColor = new Color(1f, 0.3f, 0.25f);
    public Color healNumberColor = new Color(0.4f, 1f, 0.45f);
    public Color shieldNumberColor = new Color(0.45f, 0.75f, 1f);
    public Color blockedNumberColor = new Color(0.8f, 0.85f, 0.9f);
    // The word that pops up over each unit when their cards clash (whiff).
    public string whiffFloatingText = "충돌!";
    public Color whiffTextColor = new Color(1f, 0.9f, 0.35f);

    // A "게임 종료" button in the top-right corner that closes the game (see
    // GameQuit). The run is saved, so the menu's 이어하기 starts this battle
    // again from its beginning. Untick to hide it.
    [Header("Quit button")]
    public bool showQuitButton = true;
    public string quitText = "게임 종료";
    public Vector2 quitButtonSize = new Vector2(220f, 70f);

    // A "메인 메뉴" button just under it: back to the main menu. The run is
    // kept (saved), so 이어하기 starts this battle again from its beginning.
    // After a defeat or the boss beaten the run is over, so it is forgotten.
    public bool showMenuButton = true;
    public string menuText = "메인 메뉴";
    public string menuSceneName = "MainMenu";

    // The corner buttons (게임 종료, 메인 메뉴 and the [개발] buttons) are kept
    // in one group that is only shown while this object is open. Drag the
    // battle log PANEL here (BattleLogpanel), so the buttons appear with the
    // log (the 로그 button) and stay out of the way otherwise. Empty = always shown.
    public GameObject showCornerButtonsWith;

    // The group itself (made the first time a corner button is built).
    private RectTransform cornerButtons;

    // ---------- DEVELOPER ONLY (remove before release) ----------
    // A "[개발] 즉시 승리" button in the top-right corner that wins the battle
    // at once, to test the map and rewards quickly. Untick to hide it.
    // TO REMOVE FOR GOOD: delete this field, the DEV ONLY section near the
    // end of this file, the CreateDevWinButton() line in Start(), and the
    // "partySkips" lines at the top of ResolveRound.
    // A "[개발] 턴 넘기기" button under it: the party plays NOTHING this round
    // (cards chosen so far are given back) and only the enemies act, so the
    // party's abilities can be tested before the enemies are all down.
    // A "[개발] 패 채우기" button under that: every party member gets all their
    // spent cards back (not a card already chosen this round).
    // Each button shows only if its tick box here is on AND it is switched on in
    // the developer options (GameSettings.DevWinButton / DevSkipButton / DevRefillButton).
    [Header("Developer only")]
    public bool showDevWinButton = true;
    public bool showDevSkipButton = true;
    public bool showDevRefillButton = true;
    private Button devWinButton;
    private Button devSkipButton;
    private Button devRefillButton;
    private bool devSkipRound; // true = the round about to resolve has no party cards

    // ---------- LISTS BUILT DURING SETUP (private) ----------
    // Only the units and HUDs actually in use, in matching order.
    // So playerParty[0] always goes with playerHUDs[0], and so on.
    private List<Unit> playerParty = new List<Unit>();
    private List<BattleHUD> playerHUDs = new List<BattleHUD>();
    private List<Unit> enemyParty = new List<Unit>();
    private List<BattleHUD> enemyHUDs = new List<BattleHUD>();

    // The battle log keeps only the newest few lines.
    private List<string> logMessages = new List<string>();
    private const int maxLogLines = 6; // "const" = a value that never changes

    // Which stage of the battle we're in right now.
    public BattleState state;

    // Which round of this battle it is: 1 for the first, then 2, 3...
    // (0 before the first round starts.) Abilities use it, e.g. Form Change.
    public int RoundNumber { get; private set; }

    // During SELECTION, which party member is choosing (0 = first member).
    private int selectionIndex = 0;

    // The card the current party member has clicked but not locked in yet.
    // It only becomes their real choice once they click a target.
    private Card pendingCard;

    // True while a FREE card is being played (see PlayEffectNow).
    // Undo and normal card picking wait until it is done.
    private bool playingFreeCardNow;

    // Who is taunting THIS round on each side (see the Taunt effect), or null.
    // Cards from the other team aimed at that side go to them instead.
    // Cleared at the end of every round.
    private Unit partyTaunter;
    private Unit enemyTaunter;

    // A taunt played this round waits here and starts NEXT round (see
    // StartPendingTaunts), with the shield it will give then.
    private Unit pendingPartyTaunter;
    private Unit pendingEnemyTaunter;
    private int pendingPartyTauntShield;
    private int pendingEnemyTauntShield;

    // 유혹 (a Taunt asset with Forces Highest Attack): while that side's taunt
    // is on, every unit of the OTHER team must play its highest card aimed at
    // the other team (enemies only; the player always chooses freely).
    private bool partyTauntForces;
    private bool enemyTauntForces;
    private bool pendingPartyTauntForces;
    private bool pendingEnemyTauntForces;

    // MARKS (표식, see AddMark): each marked unit has a list with one number
    // per 표식 on it = the rounds that 표식 has left. Counted down at the end of
    // every round (TickMarks); a 표식 at 0 falls off.
    private Dictionary<Unit, List<int>> markStacks = new Dictionary<Unit, List<int>>();

    // While PickCard is waiting, a click on a card in the hand is sent here
    // instead of starting a normal pick. null the rest of the time.
    private System.Action<Card> cardPickCallback;

    // REVEALED ENEMY CARDS (see RevealNextRound).
    // Enemies whose card will be shown NEXT round.
    private List<Unit> revealNextRound = new List<Unit>();
    // This round's early choices of those enemies (enemy -> its play).
    // A Dictionary looks things up by a "key", here the enemy.
    private Dictionary<Unit, BattleAction> earlyEnemyChoices = new Dictionary<Unit, BattleAction>();
    // The small card pictures on screen, so they can be removed.
    private List<GameObject> revealedCardViews = new List<GameObject>();
    private List<GameObject> partyPickViews = new List<GameObject>();

    // The party members (by position) who have locked in a card THIS round, in
    // the order they did it. Undo takes the last one off the end.
    private List<int> chosenThisRound = new List<int>();

    // ONE planned card play this round. We build a list of these, sort it, and
    // then play them out one by one.
    // (A "private class" inside a class is a helper only this script uses.)
    private class BattleAction
    {
        public Unit actor;      // who is playing the card
        public Unit target;     // who it is aimed at (an enemy for an Attack, an ally for a Heal)
        public Card card;       // the card itself (its number = how fast it is, and its effect)
        public bool whiffed;    // true if cancelled by a same-number clash
    }

    // The round's cards in play order while it plays out (null otherwise),
    // and the position of the one playing now. Used by BoostNextCard.
    private List<BattleAction> roundActions;
    private int roundIndex;

    // 속임수 boosts waiting for a unit's card NEXT round (unit -> how much).
    private Dictionary<Unit, int> pendingCardBoosts = new Dictionary<Unit, int>();

    // 매혹 (CharmAbility): enemy -> the unit it may not attack, and the round
    // in which it may not (the round AFTER it was charmed). See Charm.
    private Dictionary<Unit, Unit> charmedBy = new Dictionary<Unit, Unit>();
    private Dictionary<Unit, int> charmRound = new Dictionary<Unit, int>();

    // ---------- SMALL HELPERS ----------

    // Adds a line to the battle log and refreshes the log text on screen.
    // "public" so effects and artifacts can write to the log too.
    public void AddLog(string message)
    {
        logMessages.Add(message);

        // If we have too many lines, delete the oldest one.
        if (logMessages.Count > maxLogLines)
            logMessages.RemoveAt(0);

        // Join all lines into one string with a blank line between each.
        // "\n\n" means "start a new line, twice".
        if (battleLogText != null)
            battleLogText.text = string.Join("\n\n", logMessages);
    }

    // Shows a message in the main box AND writes a (usually longer) line to the log.
    // "public" so effects can use it too (e.g. 도발).
    public void Announce(string dialogue, string logLine)
    {
        dialogueText.text = dialogue;
        AddLog(logLine);
    }

    // Every unit in the battle, party first, then enemies (a new list each time).
    List<Unit> AllUnits()
    {
        return playerParty.Concat(enemyParty).ToList();
    }

    // Returns only the party members who are still alive.
    // ".Where(...)" is LINQ: it filters a list. "u => !u.IsDead()" reads as
    // "for each unit u, keep it if it is NOT dead".
    List<Unit> AlivePartyMembers()
    {
        return playerParty.Where(u => !u.IsDead()).ToList();
    }

    // Same thing for enemies.
    List<Unit> AliveEnemies()
    {
        return enemyParty.Where(u => !u.IsDead()).ToList();
    }

    // ---------- FOR ARTIFACTS ----------
    // "public" so artifact scripts can use them (see Artifact.cs).

    // Updates a unit's HP and shield on its HUD (after something changed them).
    public void RefreshHUD(Unit unit)
    {
        BattleHUD hud = GetHUDFor(unit);
        if (hud != null)
        {
            hud.SetHP(unit.currentHP);
            hud.SetShield(unit.Shield);
        }

        // An ability's shown name can depend on HP (e.g. 광전사), so redraw it.
        if (unit.ability != null)
            RefreshDamageEffectHUD(unit);
    }

    // Shows each party member's artifact icons right after their name on their
    // HUD panel (see BattleHUD.SetArtifacts).
    void ShowArtifactsOnHUDs()
    {
        for (int i = 0; i < playerParty.Count; i++)
            playerHUDs[i].SetArtifacts(ArtifactsFor(playerParty[i]));
    }

    // DEV ONLY: true while fighting a test battle from the developer options
    // (see TestBattleMemory). Nothing is saved and there are no rewards.
    bool IsTest => TestBattleMemory.Active;

    // True for a real battle started from the map. A test battle never counts,
    // even if the run in memory is in the middle of a map battle.
    bool MapBattle => RunMemory.InMapBattle && !IsTest;

    // The artifacts a unit holds. Only party members in a map battle (or a test
    // battle) have any (they come from RunMemory, by party position); everyone
    // else gets an empty list.
    List<Artifact> ArtifactsFor(Unit unit)
    {
        int index = playerParty.IndexOf(unit);

        if ((!MapBattle && !IsTest) || index < 0)
            return new List<Artifact>();

        return RunMemory.ArtifactsOf(index);
    }

    // WHIFF RULE for ONE card number: if 2 or more cards this round have that
    // number, it's a clash and they are all cancelled ("whiffed"), whatever team
    // they're on, even if their player was knocked out before playing. The one
    // exception: an artifact or ability can let a card ignore some of the other
    // cards (see IgnoresClash). A card is cancelled if ANY other card with its
    // number is not ignored. Called in ResolveRound just before that number's
    // cards play, so it sees the battle as it is at that moment.
    void MarkClashes(List<BattleAction> actions, int number)
    {
        List<BattleAction> group = actions.Where(a => a.card.number == number).ToList();
        if (group.Count < 2)
            return;

        foreach (BattleAction action in group)
        {
            // ".Any(...)" is LINQ: true if at least one item matches.
            action.whiffed = group.Any(other =>
                other != action && !IgnoresClash(action.actor, other.actor));

            // Tell the player when a clash immunity was taken away (노인's 통찰).
            foreach (BattleAction other in group)
            {
                if (other != action && ImmunityDenied(action.actor, other.actor))
                    AddLog("(" + other.actor.unitName + "의 " + other.actor.ability.abilityName + ": "
                        + action.actor.unitName + "의 카드는 충돌을 무시할 수 없습니다)");
            }
        }
    }

    // True if "other"'s ability takes away "unit"'s clash immunity AND the
    // unit really had one against it (so there is something to deny).
    bool ImmunityDenied(Unit unit, Unit other)
    {
        if (other.ability == null || !other.ability.DeniesClashImmunity(other, unit, this))
            return false;

        return HasClashImmunity(unit, other);
    }

    // True if one of the unit's artifacts (or its ability) lets its card
    // ignore a clash with "other"'s card, and "other" doesn't take that away.
    bool IgnoresClash(Unit unit, Unit other)
    {
        // 노인's 통찰 (or any ability like it): no immunity against his cards.
        if (other.ability != null && other.ability.DeniesClashImmunity(other, unit, this))
            return false;

        return HasClashImmunity(unit, other);
    }

    // True if one of the unit's artifacts (or its ability) would let its card
    // ignore a clash with "other"'s card.
    bool HasClashImmunity(Unit unit, Unit other)
    {
        // They are enemies if exactly one of them is in the party.
        bool otherIsEnemy = playerParty.Contains(unit) != playerParty.Contains(other);

        foreach (Artifact artifact in ArtifactsFor(unit))
        {
            if (artifact.IgnoresClash(unit, other, otherIsEnemy))
                return true;
        }

        // The unit's own ability can do it too (e.g. 그림자's 광전사 at low HP).
        if (unit.ability != null && unit.ability.IgnoresClash(unit, other, this))
            return true;

        return false;
    }

    // How strong a played card is: its printed number, changed by every
    // artifact the party holds (an artifact can affect enemy cards too, so ALL
    // holders are asked, not just the card's owner). Never below 0.
    // Speed and clashes keep using the printed number (card.number).
    int CardStrength(Unit cardOwner, Card card)
    {
        int strength = card.number;

        foreach (Unit holder in playerParty)
        {
            bool ownerIsEnemy = playerParty.Contains(holder) != playerParty.Contains(cardOwner);

            foreach (Artifact artifact in ArtifactsFor(holder))
                strength = artifact.ModifyCardStrength(holder, cardOwner, ownerIsEnemy, card, strength);
        }

        return Mathf.Max(0, strength);
    }

    // Finds the HUD that belongs to a unit, whichever side it's on.
    // Returns null if the unit isn't in either party.
    BattleHUD GetHUDFor(Unit unit)
    {
        // IndexOf gives the position in the list, or -1 if it isn't there.
        int enemyIndex = enemyParty.IndexOf(unit);
        if (enemyIndex >= 0)
            return enemyHUDs[enemyIndex];

        int playerIndex = playerParty.IndexOf(unit);
        if (playerIndex >= 0)
            return playerHUDs[playerIndex];

        return null;
    }

    // ---------- STEP 1: SETUP ----------

    // Start() runs once, automatically, right before the first frame.
    void Start()
    {
        // 전투 속도 (see GameSettings). Time.timeScale = how fast game time
        // runs: 2 = every animation, pause and WaitForSeconds takes half as
        // long. It is set back to 1 when the battle scene closes (OnDestroy).
        Time.timeScale = GameSettings.BattleSpeed;

        // Make sure the end-of-battle panel is hidden when the battle begins.
        if (endScreen != null)
            endScreen.Hide();

        // Without a hand display the game can't show cards, so stop early
        // with a clear message instead of crashing later.
        if (handDisplay == null)
        {
            Debug.LogError("BattleSystem: Hand Display is not assigned.");
            return;
        }

        // Connect the hand's events to this script. The hand tells us when a card
        // is picked or cancelled, and asks "is there a valid target here?" and
        // "play the card on whatever is here". (A method name with no brackets,
        // like OnCardSelected, hands over the method itself to be called later.)
        handDisplay.onCardSelected = OnCardSelected;
        handDisplay.onSelectionCancelled = OnSelectionCancelled;
        handDisplay.isValidTargetAt = IsValidTargetAt;
        handDisplay.tryPlayAt = TryPlayAt;

        // Connect the Undo button, if there is one. AddListener tells the button
        // "when you are clicked, call OnUndoClicked". It starts greyed out.
        if (undoButton != null)
        {
            undoButton.onClick.AddListener(OnUndoClicked);
            undoButton.interactable = false;
        }

        state = BattleState.START;

        // StartCoroutine runs a function that is allowed to pause (see SetupBattle).
        StartCoroutine(SetupBattle());

        CreateQuitButton();
        CreateDevWinButton(); // DEV ONLY
    }

    // OnDestroy runs when this object is thrown away, for example when another
    // scene loads. The battle speed must not carry over to the map or menu.
    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    // The group that holds every corner button: an empty object filling the
    // Canvas (it has no picture, so it never blocks clicks). Made once.
    Transform CornerButtonsRoot()
    {
        if (cornerButtons == null)
        {
            RectTransform canvasRoot = UIBuilder.FindCanvasRoot(this);
            GameObject go = new GameObject("Corner Buttons", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            cornerButtons = (RectTransform)go.transform;
            UIBuilder.Fill(cornerButtons);
            UpdateCornerButtons();
        }
        return cornerButtons;
    }

    // Update runs every frame: the corner buttons show only while the log is open.
    void Update()
    {
        UpdateCornerButtons();
    }

    void UpdateCornerButtons()
    {
        if (cornerButtons == null || showCornerButtonsWith == null)
            return;

        bool show = showCornerButtonsWith.activeInHierarchy;
        if (cornerButtons.gameObject.activeSelf != show)
        {
            cornerButtons.gameObject.SetActive(show);
            if (show)
                cornerButtons.SetAsLastSibling(); // drawn over the log panel
        }
    }

    // Builds the "게임 종료" corner button, if Show Quit Button is ticked.
    // Also builds the "메인 메뉴" button under it, if Show Menu Button is ticked.
    void CreateQuitButton()
    {
        if (dialogueText == null)
            return;

        float top = -30f; // corner buttons sit 30 px from the corner

        if (showQuitButton)
        {
            UIBuilder.CreateCornerButton(CornerButtonsRoot(), "QuitButton", quitText,
                dialogueText.font, 24, quitButtonSize,
                new Color(0.7f, 0.75f, 0.85f), new Color(0.12f, 0.1f, 0.1f), GameQuit.Quit);
            top -= quitButtonSize.y + 10f;
        }

        if (showMenuButton && !string.IsNullOrEmpty(menuSceneName))
        {
            Button menu = UIBuilder.CreateCornerButton(CornerButtonsRoot(), "MenuButton", menuText,
                dialogueText.font, 24, quitButtonSize,
                new Color(0.7f, 0.75f, 0.85f), new Color(0.12f, 0.1f, 0.1f), GoToMainMenu);
            ((RectTransform)menu.transform).anchoredPosition = new Vector2(-30f, top);
        }
    }

    // "메인 메뉴": back to the menu. If the run is already over (lost, or the
    // boss beaten) it is forgotten first, so 이어하기 can't bring it back.
    void GoToMainMenu()
    {
        // (A test battle never ends the run.)
        bool runOver = !IsTest && (state == BattleState.LOST || (state == BattleState.WON && RunMemory.BattleIsFinal));
        if (runOver)
        {
            RunMemory.Reset();
            StageMemory.Reset();
        }

        UnityEngine.SceneManagement.SceneManager.LoadScene(menuSceneName);
    }

    // How far down the dev buttons start: under the quit and menu buttons.
    float DevButtonsTop()
    {
        if (dialogueText == null)
            return -30f;

        float top = -30f;
        if (showQuitButton)
            top -= quitButtonSize.y + 10f;
        if (showMenuButton && !string.IsNullOrEmpty(menuSceneName))
            top -= quitButtonSize.y + 10f;
        return top;
    }

    // Spawns one unit per prefab into the next free slot, fills in that
    // slot's HUD, and hides every slot nobody ended up using.
    //   prefabs  = the fighters to spawn
    //   slots    = the spots to put them in
    //   party    = the list we fill with the spawned units
    //   huds     = the list we fill with the matching HUDs
    //   sideName = "Player" or "Enemy", only used in warning messages
    //   onSpawned = OPTIONAL: a function to run on each new unit, BEFORE its HUD is
    //               filled in. It is given the prefab's position in the list.
    //               ("= null" makes this input optional: callers can leave it out.)
    void SpawnSide(List<GameObject> prefabs, List<BattleSlot> slots,
        List<Unit> party, List<BattleHUD> huds, string sideName,
        System.Action<int, Unit> onSpawned = null)
    {
        party.Clear();
        huds.Clear();

        int slotIndex = 0; // which slot we are about to fill

        for (int prefabIndex = 0; prefabIndex < prefabs.Count; prefabIndex++)
        {
            GameObject prefab = prefabs[prefabIndex];

            // Skip empty entries in the list.
            if (prefab == null)
                continue;

            // Skip over any slot that is missing its station or HUD.
            while (slotIndex < slots.Count && !slots[slotIndex].IsValid)
            {
                Debug.LogWarning(sideName + " slot " + slotIndex + " is missing its Station or HUD - skipping it.");
                slotIndex++;
            }

            // More units than slots? Warn and stop adding.
            if (slotIndex >= slots.Count)
            {
                Debug.LogWarning(sideName + ": more prefabs than slots. Add more slots to fit them all.");
                break;
            }

            BattleSlot slot = slots[slotIndex];

            // Instantiate = create a copy of the prefab in the scene,
            // as a child of the slot's station.
            GameObject go = Instantiate(prefab, slot.station);
            Unit unit = go.GetComponent<Unit>();

            // A fighter prefab must have the Unit script on it.
            if (unit == null)
            {
                Debug.LogWarning(sideName + ": prefab " + prefab.name + " has no Unit component - skipping it.");
                Destroy(go);
                continue;
            }

            // Let the caller change the unit first (for example give it a
            // different deck), so the HUD shows the final values.
            if (onSpawned != null)
                onSpawned(prefabIndex, unit);

            // Make sure the HUD is visible (it may have been hidden), then fill it.
            slot.hud.gameObject.SetActive(true);
            slot.hud.SetHUD(unit);

            party.Add(unit);
            huds.Add(slot.hud);
            slotIndex++;
        }

        // Hide the HUDs of any slots nobody is standing in.
        for (int i = slotIndex; i < slots.Count; i++)
        {
            if (slots[i].hud != null)
                slots[i].hud.gameObject.SetActive(false);
        }
    }

    // A COROUTINE: a function that can pause and continue later without
    // freezing the game. It returns IEnumerator, and each
    // "yield return ..." is a point where it can wait.
    IEnumerator SetupBattle()
    {
        // Who fights: the party picked at the start of the run, or else the
        // shared default party (Party Data), or else the list on this object.
        List<GameObject> partyPrefabs;
        if (RunMemory.HasChosenParty)
            partyPrefabs = RunMemory.PartyPrefabs(partyData);
        else if (partyData != null)
            partyPrefabs = partyData.memberPrefabs;
        else
            partyPrefabs = playerPrefabs;

        SpawnSide(partyPrefabs, playerSlots, playerParty, playerHUDs, "Player");

        // Enemies: from the current stage's Enemy Setup if there are stages,
        // otherwise from the Enemy Prefabs list.
        EnemySetup setup = CurrentSetup();

        if (IsTest)
        {
            // DEV ONLY: the enemies set up in the developer options, each with
            // its optional max HP, deck and behavior.
            List<TestEnemy> testEnemies = TestBattleMemory.Enemies();
            SpawnSide(testEnemies.Select(e => e.prefab).ToList(), enemySlots, enemyParty, enemyHUDs, "Enemy",
                (index, unit) => ApplyTestEnemy(testEnemies[index], unit));
        }
        else if (setup != null)
        {
            // Pull the prefabs out of the setup's entries, in order.
            List<GameObject> setupPrefabs = setup.enemies.Select(e => e.prefab).ToList();

            // After each enemy spawns, apply that entry's optional deck and behavior.
            SpawnSide(setupPrefabs, enemySlots, enemyParty, enemyHUDs, "Enemy",
                (index, unit) => ApplySetupEntry(setup.enemies[index], unit));
        }
        else
        {
            SpawnSide(enemyPrefabs, enemySlots, enemyParty, enemyHUDs, "Enemy");
        }

        // A battle needs at least one fighter on each side.
        if (playerParty.Count == 0 || enemyParty.Count == 0)
        {
            Debug.LogError("BattleSystem: need at least one player and one enemy to start.");
            yield break; // stop this coroutine
        }

        // On the map, artifacts, placed effects and HP carry over.
        if (MapBattle)
        {
            // Effects won earlier in the run go into their frames.
            RunMemory.ApplyPlacedEffects(playerParty);

            // Max HP bonuses from artifacts. The prefab starts at full HP, so
            // current HP goes up by the same amount.
            for (int i = 0; i < playerParty.Count; i++)
            {
                int bonus = RunMemory.MaxHPBonus(i);
                playerParty[i].maxHP += bonus;
                playerParty[i].currentHP += bonus;
            }

            // Put back the HP the party had after the last won battle.
            RunMemory.ApplyPartyHP(playerParty);

            // Refill the party HUDs (SetHUD also updates the max HP on the bar).
            for (int i = 0; i < playerParty.Count; i++)
                playerHUDs[i].SetHUD(playerParty[i]);

            // The "battle start" moment for every artifact.
            foreach (Unit member in playerParty)
            {
                foreach (Artifact artifact in ArtifactsFor(member))
                    artifact.OnBattleStart(member, this);
            }

            ShowArtifactsOnHUDs();
        }
        else if (IsTest)
        {
            // DEV ONLY: the run's decks (with dev edits) and artifacts, but
            // always at FULL HP, and nothing is saved back.
            RunMemory.ApplyPlacedEffects(playerParty);

            for (int i = 0; i < playerParty.Count; i++)
            {
                int bonus = RunMemory.MaxHPBonus(i);
                playerParty[i].maxHP += bonus;
                playerParty[i].currentHP = playerParty[i].maxHP;
                playerHUDs[i].SetHUD(playerParty[i]);
            }

            foreach (Unit member in playerParty)
            {
                foreach (Artifact artifact in ArtifactsFor(member))
                    artifact.OnBattleStart(member, this);
            }

            ShowArtifactsOnHUDs();
            AddLog("(개발용 테스트 전투)");
        }

        // Collect every enemy's name into a list of strings.
        // ".Select(...)" is LINQ: it picks one value out of each item.
        List<string> enemyNames = enemyParty.Select(u => u.unitName).ToList();

        // Different message for one enemy versus several.
        string introText = enemyNames.Count == 1
            ? "야생의 " + enemyNames[0] + "이(가) 나타났다..."
            : "적들이 나타났다: " + string.Join(", ", enemyNames) + "!";

        // With stages, say which stage this is first, like "스테이지 2 / 3: 숲의 입구".
        // From the map: just the fight's name. From the Stages list: its number too.
        if (MapBattle)
            AddLog("(" + setup.setupName + ")");
        else if (setup != null)
            AddLog("(스테이지 " + (CurrentStageIndex() + 1) + " / " + stages.Count + ": " + setup.setupName + ")");

        Announce(introText, introText);

        // Pause this function for 2 seconds so the player can read the message.
        yield return new WaitForSeconds(2f);

        // The "battle start" moment for every ability (e.g. 꽃잎's first petal).
        foreach (Unit unit in AllUnits().ToList())
        {
            if (unit.ability != null && !unit.IsDead())
                yield return unit.ability.OnBattleStart(unit, this);
        }

        BeginSelectionPhase();
    }

    // ---------- STEP 2: SELECTION ----------

    // Starts a new round of choosing, beginning with the first party member.
    void BeginSelectionPhase()
    {
        state = BattleState.SELECTION;
        selectionIndex = 0;
        chosenThisRound.Clear(); // a new round: nothing to undo yet
        RefreshPartyPicks();     // and no picks shown

        // A new round: tell every standing unit's ability (e.g. a form change).
        RoundNumber++;
        foreach (Unit unit in AllUnits())
        {
            if (unit.ability != null && !unit.IsDead())
                unit.ability.OnRoundStart(unit, RoundNumber, this);

            RefreshDamageEffectHUD(unit); // also redraws the name an ability gives
        }

        // Taunts played last round start now, BEFORE any enemy picks a target.
        StartPendingTaunts();

        // Every enemy chooses its card and target now, before the party (shown
        // with 적 의도 표시 on, or for enemies marked by 간파 / 예지).
        ChooseEnemyCardsEarly();

        PromptNextPartyMemberSelection();
    }

    // Moves on to the next party member who needs to choose. When everyone
    // has chosen, it starts the resolve step. Each member does two things:
    // pick a card, then pick a target. Nothing happens yet.
    void PromptNextPartyMemberSelection()
    {
        // Skip party members who are already defeated.
        while (selectionIndex < playerParty.Count && playerParty[selectionIndex].IsDead())
            selectionIndex++;

        // Turn every gold highlight off, then light up only the current member.
        for (int i = 0; i < playerHUDs.Count; i++)
            playerHUDs[i].SetActiveTurn(false);

        // If we've gone past the last member, everyone has chosen. Time to resolve.
        if (selectionIndex >= playerParty.Count)
        {
            StartCoroutine(ResolveRound());
            RefreshUndoButton(); // the round has started, so undo is no longer allowed
            return;
        }

        Unit currentMember = playerParty[selectionIndex];
        playerHUDs[selectionIndex].SetActiveTurn(true);

        PromptCardSelection(currentMember);
        RefreshUndoButton();
    }

    // Undo is only clickable while choosing, and only once someone has locked in a card.
    void RefreshUndoButton()
    {
        if (undoButton != null)
            undoButton.interactable = (state == BattleState.SELECTION && chosenThisRound.Count > 0
                && !playingFreeCardNow);
    }

    // Runs when the Undo button is clicked: the most recent party member gets
    // their card back and it becomes their turn again.
    void OnUndoClicked()
    {
        if (state != BattleState.SELECTION || chosenThisRound.Count == 0 || playingFreeCardNow)
            return;

        // Take the last entry off the end of the list.
        int lastIndex = chosenThisRound[chosenThisRound.Count - 1];
        chosenThisRound.RemoveAt(chosenThisRound.Count - 1);

        playerParty[lastIndex].UndoChoice();
        RefreshPartyPicks(); // its small card goes away

        // Drop whatever the current member had picked but not played yet.
        pendingCard = null;
        handDisplay.Clear();
        ClearTargeting();

        // Go back to that member's turn. This shows their hand again (with the
        // card returned) and updates the gold highlight and the Undo button.
        selectionIndex = lastIndex;
        PromptNextPartyMemberSelection();
    }

    // Part 1 of a member's turn: deal their hand out as cards. The hand display
    // handles hovering, clicking and dragging, and tells us (through the events
    // connected in Start) when a card is picked, cancelled or played.
    void PromptCardSelection(Unit member)
    {
        pendingCard = null;
        dialogueText.text = member.unitName + ", 카드를 선택하세요:";

        handDisplay.Show(member.GetHand());
    }

    // Called by the hand when the player picks a card (a click, or the start of
    // a drag). The card isn't spent yet: it is only a PICK until a target is
    // chosen, so the player can still cancel or pick a different card.
    void OnCardSelected(Card card)
    {
        // An effect (like 서치) is asking the player to pick a card (see PickCard).
        // This comes first, because a turn-using effect asks while the
        // round is already playing out (not in SELECTION).
        if (cardPickCallback != null)
        {
            cardPickCallback(card);
            return;
        }

        if (state != BattleState.SELECTION)
            return;

        if (playingFreeCardNow)
            return;

        Unit member = CurrentMember();
        if (member == null)
            return;

        pendingCard = card;
        ShowTargetsFor(member, card);
    }

    // Called by the hand when the pick is cancelled (right-click, clicking
    // empty space, or dropping the card on nothing).
    void OnSelectionCancelled()
    {
        if (state != BattleState.SELECTION || playingFreeCardNow)
            return;

        pendingCard = null;
        ClearTargeting();

        Unit member = CurrentMember();
        if (member != null)
            dialogueText.text = member.unitName + ", 카드를 선택하세요:";
    }

    // The party member whose turn it is to choose, or null if everyone is done.
    Unit CurrentMember()
    {
        if (selectionIndex < playerParty.Count)
            return playerParty[selectionIndex];

        return null;
    }

    // Finds the glowing (targetable) panel under a point on the screen, or null.
    BattleHUD TargetableHUDAt(Vector2 screenPoint)
    {
        foreach (BattleHUD hud in playerHUDs)
        {
            if (hud.IsTargetable && hud.ContainsScreenPoint(screenPoint))
                return hud;
        }

        foreach (BattleHUD hud in enemyHUDs)
        {
            if (hud.IsTargetable && hud.ContainsScreenPoint(screenPoint))
                return hud;
        }

        return null;
    }

    // The hand asks this every frame while a card is picked, to color the arrow.
    bool IsValidTargetAt(Vector2 screenPoint)
    {
        return TargetableHUDAt(screenPoint) != null;
    }

    // The hand calls this when a dragged card is released at a point. If a valid
    // target is there, play the card on it (the same as clicking that target).
    bool TryPlayAt(Vector2 screenPoint)
    {
        BattleHUD hud = TargetableHUDAt(screenPoint);

        if (hud == null)
            return false;

        hud.SelectAsTarget();
        return true;
    }

    // Part 2 of a member's turn: light up the panels the picked card is allowed
    // to target. An attack (or an Enemy effect) can go to any living enemy, an
    // Ally effect to any living ally (the user included), a Self effect only to
    // the user's own panel.
    void ShowTargetsFor(Unit member, Card card)
    {
        // Start from a clean slate, in case a different card was picked before.
        ClearTargeting();

        // A Self effect: the player confirms it by clicking (or dragging onto)
        // their OWN panel, so only that panel lights up.
        if (card.IsSelf)
        {
            dialogueText.text = member.unitName + ", " + card.EffectName + " 사용: 자신을 선택하세요";

            int index = playerParty.IndexOf(member);
            playerHUDs[index].SetTargetable(true, () => OnTargetChosen(member, member));
            return;
        }

        // Ally effects go to allies; attacks and Enemy effects go to enemies.
        if (card.TargetsAllies)
        {
            dialogueText.text = member.unitName + ", " + card.EffectName + " 대상을 선택하세요:";

            for (int i = 0; i < playerParty.Count; i++)
            {
                Unit ally = playerParty[i];

                // Only living allies can be healed.
                if (!ally.IsDead())
                    // "() => ..." = a tiny function that runs LATER, when this
                    // panel is clicked.
                    playerHUDs[i].SetTargetable(true, () => OnTargetChosen(member, ally));
            }
        }
        else
        {
            dialogueText.text = card.IsAttack
                ? member.unitName + ", 공격할 대상을 선택하세요:"
                : member.unitName + ", " + card.EffectName + " 대상을 선택하세요:";

            // An enemy is taunting this round: only it can be picked.
            Unit taunter = TaunterAgainst(member);
            if (taunter != null)
                dialogueText.text = member.unitName + ", 적의 도발! " + taunter.unitName + "만 노릴 수 있습니다:";

            // 매혹 (if an enemy has it): enemies this member may not attack this
            // round are left out, unless no other enemy is standing.
            bool anyAllowed = AliveEnemies().Exists(e => !IsCharmedAgainst(member, e));

            for (int i = 0; i < enemyParty.Count; i++)
            {
                Unit enemy = enemyParty[i];
                bool charmed = anyAllowed && IsCharmedAgainst(member, enemy);

                // Only living enemies can be attacked (only the taunter, if any).
                if (!enemy.IsDead() && !charmed && (taunter == null || enemy == taunter))
                    enemyHUDs[i].SetTargetable(true, () => OnTargetChosen(member, enemy));
            }
        }
    }

    // Turns targeting off on every panel on both sides.
    void ClearTargeting()
    {
        foreach (BattleHUD hud in playerHUDs)
            hud.SetTargetable(false, null);

        foreach (BattleHUD hud in enemyHUDs)
            hud.SetTargetable(false, null);

        // Turning targeting off also reset the panel colors, so bring back the
        // gold glow on whoever's turn it is.
        if (selectionIndex < playerHUDs.Count)
            playerHUDs[selectionIndex].SetActiveTurn(true);
    }

    // Runs when the player clicks a highlighted target. This LOCKS IN the
    // pending card (spending it) together with that target.
    void OnTargetChosen(Unit member, Unit target)
    {
        // Ignore clicks if we're not in the selection stage, or no card is picked.
        if (state != BattleState.SELECTION || pendingCard == null || playingFreeCardNow)
            return;

        // A FREE card happens right away, and the member keeps their turn.
        if (pendingCard.IsFree)
        {
            StartCoroutine(PlayEffectNow(member, target, pendingCard));
            return;
        }

        // Spend the card. If it isn't in the hand, ignore the click.
        if (!member.ChooseCard(pendingCard))
            return;

        member.ChosenTarget = target;
        pendingCard = null;
        chosenThisRound.Add(selectionIndex); // remember it, so it can be undone
        RefreshPartyPicks();                 // show the pick above their panel

        handDisplay.Clear(); // remove the card buttons
        ClearTargeting();    // turn the target highlights off

        // Move on to the next party member.
        selectionIndex++;
        PromptNextPartyMemberSelection();
    }

    // Plays a FREE card (an effect with Uses Turn off) during selection: spend
    // it, let the effect happen on the chosen target, then show the member's
    // hand again so they can still pick their card for the round.
    IEnumerator PlayEffectNow(Unit member, Unit target, Card card)
    {
        pendingCard = null;

        if (!member.SpendCard(card))
            yield break;

        playingFreeCardNow = true;
        handDisplay.Clear();
        ClearTargeting();
        RefreshUndoButton();

        yield return PlayCard(member, target, card);

        playingFreeCardNow = false;
        PromptCardSelection(member); // the hand again, with any returned cards
        RefreshUndoButton();
    }

    // Makes one card happen: an attack deals damage, an effect runs its Play.
    // The strength is the card's number, changed by any artifacts. Used both
    // when the round plays out and by free cards.
    IEnumerator PlayCard(Unit actor, Unit target, Card card)
    {
        int strength = CardStrength(actor, card);
        if (strength != card.number)
            AddLog("(유물 효과: " + actor.unitName + "의 " + card.number
                + "번 카드 세기 " + card.number + " → " + strength + ")");

        if (card.IsAttack)
        {
            yield return ApplyAttack(actor, target, strength);
        }
        else
        {
            // Self effects (리필, 도발...) don't write their own "who did what"
            // line, so announce them here.
            if (card.IsSelf)
                AddLog(actor.unitName + "이(가) " + card.EffectName + " 사용!");

            // "yield return" on another coroutine waits until that one is done.
            yield return card.effect.Play(actor, target, strength, card, this);
        }

        // Tell the player's ability the card has played (e.g. 형태 변화 counts it).
        if (actor.ability != null && !actor.IsDead())
            actor.ability.OnCardPlayed(actor, card, this);
    }

    // True if the unit is in the player's party (false for enemies).
    public bool IsPartyMember(Unit unit)
    {
        return playerParty.Contains(unit);
    }

    // For effects: the living members of "unit"'s own team (unit included).
    public List<Unit> LivingAlliesOf(Unit unit)
    {
        return playerParty.Contains(unit) ? AlivePartyMembers() : AliveEnemies();
    }

    // For effects: the living members of the OTHER team from "unit".
    public List<Unit> LivingEnemiesOf(Unit unit)
    {
        return playerParty.Contains(unit) ? AliveEnemies() : AlivePartyMembers();
    }

    // Puts one 표식 on "target" that lasts "rounds" rounds (the round it is
    // placed in counts, like 강화). At most "maxStacks" 표식 fit on one unit:
    // when it is full, the one closest to running out is renewed instead.
    // On its own a 표식 does nothing; abilities like 사냥꾼 read it (BonusDamage).
    public void AddMark(Unit target, int rounds, int maxStacks)
    {
        if (target == null || rounds <= 0 || maxStacks <= 0)
            return;

        List<int> stacks;
        if (!markStacks.TryGetValue(target, out stacks))
        {
            stacks = new List<int>();
            markStacks[target] = stacks;
        }

        if (stacks.Count < maxStacks)
        {
            stacks.Add(rounds);
        }
        else
        {
            // Full: renew the 표식 with the fewest rounds left.
            int shortest = stacks.IndexOf(stacks.Min());
            stacks[shortest] = rounds;
        }

        RefreshDamageEffectHUD(target);
    }

    // How many 표식 are on "unit" right now.
    public int MarkCount(Unit unit)
    {
        List<int> stacks;
        return markStacks.TryGetValue(unit, out stacks) ? stacks.Count : 0;
    }

    // The rounds left on the 표식 that will fall off first (0 = none).
    int MarkSoonestRoundsLeft(Unit unit)
    {
        List<int> stacks;
        return (markStacks.TryGetValue(unit, out stacks) && stacks.Count > 0) ? stacks.Min() : 0;
    }

    // End of a round: every 표식 loses a round, and those at 0 fall off.
    // (The HUDs are redrawn by TickDamageEffects right after.)
    void TickMarks()
    {
        foreach (List<int> stacks in markStacks.Values)
        {
            for (int i = 0; i < stacks.Count; i++)
                stacks[i]--;

            // RemoveAll = remove every item that matches.
            stacks.RemoveAll(r => r <= 0);
        }
    }

    // Extra flat damage when "attacker" hits "defender": every unit's ability
    // is asked (so an ability can help teammates, like 사냥꾼).
    int AbilityBonusDamage(Unit attacker, Unit defender)
    {
        int total = 0;
        foreach (Unit unit in AllUnits())
        {
            if (unit.ability != null)
                total += unit.ability.BonusDamage(unit, attacker, defender, this);
        }
        return total;
    }

    // For abilities like 간파: "enemy" picks its card early NEXT round and
    // shows it to the player. Lasts that one round only.
    public void RevealNextRound(Unit enemy)
    {
        if (enemy != null && !IsPartyMember(enemy) && !revealNextRound.Contains(enemy))
            revealNextRound.Add(enemy);
    }

    // True if "enemy" is already going to show its card at the next reveal.
    // An ability's OnRoundStart can still add one for THIS round (예지): the
    // reveal runs right after OnRoundStart in BeginSelectionPhase.
    public bool IsRevealPending(Unit enemy)
    {
        return revealNextRound.Contains(enemy);
    }

    // Runs at the start of each round: EVERY standing enemy picks its card and
    // target now, before the party chooses (so it can't see the party's
    // cards; a Clasher may peek at their hands instead). ResolveRound uses
    // these choices instead of asking the enemy again.
    // Which choices the player gets to SEE: all of them with 적 의도 표시 on
    // (with the target), else only enemies marked by 간파 / 예지 (card only).
    void ChooseEnemyCardsEarly()
    {
        ClearRevealedCards();

        bool showIntent = GameSettings.ShowEnemyIntent;

        foreach (Unit enemy in AliveEnemies())
        {
            Card card = ChooseCardFor(enemy);
            Unit target = ChooseTargetFor(enemy, card);
            earlyEnemyChoices[enemy] = new BattleAction { actor = enemy, target = target, card = card };

            if (!showIntent && !revealNextRound.Contains(enemy))
                continue; // chosen, but kept secret

            ShowRevealedCard(enemy, card, showIntent ? target : null);

            string cardText = card.IsAttack ? card.number + "번 공격" : card.number + "번 " + card.EffectName;
            if (showIntent)
                AddLog("(" + enemy.unitName + "의 의도: " + cardText + " → " + IntentTargetName(enemy, target) + ")");
            else
                AddLog("(" + enemy.unitName + "의 카드가 드러났습니다: " + cardText + ")");
        }

        // Only for one round: hit them again to keep seeing their cards.
        revealNextRound.Clear();
    }

    // Who an enemy's intent is aimed at, for the player: the target's name,
    // or "자신" when it targets itself.
    string IntentTargetName(Unit enemy, Unit target)
    {
        if (target == null)
            return "?";
        return target == enemy ? "자신" : target.unitName;
    }

    // Puts a small picture of "card" above the enemy's panel (see MiniCard).
    // With "target" given (enemy intent), a "→ name" line goes above the card.
    void ShowRevealedCard(Unit enemy, Card card, Unit target = null)
    {
        GameObject view = CreateMiniCardOver(enemy, card, target);
        if (view != null)
            revealedCardViews.Add(view);
    }

    // Redraws the small cards above the party's panels: one for every member
    // who has picked this round (chosenThisRound), with "→ target". Called
    // whenever a pick is made or taken back, and at every round start.
    void RefreshPartyPicks()
    {
        foreach (GameObject view in partyPickViews)
        {
            if (view != null)
                Destroy(view);
        }
        partyPickViews.Clear();

        if (!showPartyPicks || (state != BattleState.SELECTION && state != BattleState.RESOLVE))
            return;

        foreach (int index in chosenThisRound)
        {
            Unit member = playerParty[index];
            if (member.ChosenCard == null)
                continue;

            GameObject view = CreateMiniCardOver(member, member.ChosenCard, member.ChosenTarget);
            if (view != null)
                partyPickViews.Add(view);
        }
    }

    // Builds one small card above "unit"'s panel, with an optional "→ target"
    // strip on top (red = aimed at the other team, green = own team / self).
    // Returns it (null if the unit has no panel).
    GameObject CreateMiniCardOver(Unit unit, Card card, Unit target)
    {
        BattleHUD hud = GetHUDFor(unit);
        if (hud == null)
            return null;

        // The hand's look (attack color and caption), if there is a hand.
        Color attackColor = handDisplay != null ? handDisplay.attackCardColor : new Color(1f, 0.96f, 0.82f);
        string attackCaption = handDisplay != null ? handDisplay.attackCaption : "공격";
        Font font = (handDisplay != null && handDisplay.cardFont != null) ? handDisplay.cardFont : dialogueText.font;

        GameObject view = MiniCard.Create(hud.transform, card, font, revealedCardSize, attackColor, attackCaption);

        // Pinned to the panel's top-right corner, sitting just above it.
        RectTransform rt = (RectTransform)view.transform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = revealedCardOffset;

        // The target, in a dark strip just ABOVE the card (below it is the
        // panel's name line), so the player sees who will be hit (or healed).
        if (target != null)
        {
            Image strip = UIBuilder.CreateImage(view.transform, "Intent Target", new Color(0f, 0f, 0f, 0.75f));
            strip.raycastTarget = false;
            UIBuilder.SetAnchors(strip.rectTransform, new Vector2(-0.3f, 1f), new Vector2(1.3f, 1f),
                new Vector2(0f, 2f), new Vector2(0f, 30f));

            Text label = UIBuilder.CreateText(strip.transform, "Label", "→ " + IntentTargetName(unit, target),
                font, 20);
            bool atOtherTeam = IsPartyMember(target) != IsPartyMember(unit);
            label.color = atOtherTeam ? new Color(1f, 0.55f, 0.5f) : new Color(0.6f, 1f, 0.65f);
            label.raycastTarget = false;
            UIBuilder.Fill(label.rectTransform);
        }

        return view;
    }

    // Removes every revealed card picture and forgets this round's early choices.
    void ClearRevealedCards()
    {
        foreach (GameObject view in revealedCardViews)
        {
            if (view != null)
                Destroy(view);
        }
        revealedCardViews.Clear();
        earlyEnemyChoices.Clear();
    }

    // For the Taunt effect: schedules a taunt for the NEXT round. Then, for that
    // whole round, every card from the other team aimed at "unit"'s team goes
    // to "unit" instead, and "unit" gets a shield of "shield" when it starts.
    // (A second taunt on the same side this round replaces the first.)
    public void SetTaunt(Unit unit, int shield, bool forcesHighest = false)
    {
        Unit old;
        if (IsPartyMember(unit))
        {
            old = pendingPartyTaunter;
            pendingPartyTaunter = unit;
            pendingPartyTauntShield = shield;
            pendingPartyTauntForces = forcesHighest;
        }
        else
        {
            old = pendingEnemyTaunter;
            pendingEnemyTaunter = unit;
            pendingEnemyTauntShield = shield;
            pendingEnemyTauntForces = forcesHighest;
        }

        // Show the "도발 예정" icon now (and take it off a replaced taunter).
        if (old != null && old != unit)
            RefreshDamageEffectHUD(old);
        RefreshDamageEffectHUD(unit);
    }

    // True if "unit" has played 도발 and it starts next round (for the HUD tag).
    public bool IsTauntPending(Unit unit)
    {
        return unit != null && (unit == pendingPartyTaunter || unit == pendingEnemyTaunter);
    }

    // Called at the start of every round: the taunts scheduled last round
    // become active for this round (unless the taunter has fallen since).
    void StartPendingTaunts()
    {
        Unit partyNext = pendingPartyTaunter;
        Unit enemyNext = pendingEnemyTaunter;
        int partyShield = pendingPartyTauntShield;
        int enemyShield = pendingEnemyTauntShield;
        partyTauntForces = pendingPartyTauntForces;
        enemyTauntForces = pendingEnemyTauntForces;
        pendingPartyTauntForces = false;
        pendingEnemyTauntForces = false;

        // Clear the waiting ones FIRST, so the "도발 예정" icons go away
        // (even on a taunter who fell before the round began).
        pendingPartyTaunter = null;
        pendingEnemyTaunter = null;
        pendingPartyTauntShield = 0;
        pendingEnemyTauntShield = 0;
        if (partyNext != null) RefreshDamageEffectHUD(partyNext);
        if (enemyNext != null) RefreshDamageEffectHUD(enemyNext);

        partyTaunter = StartTaunt(partyNext, partyShield);
        enemyTaunter = StartTaunt(enemyNext, enemyShield);
    }

    // Starts one taunt: gives the shield, logs it and returns the taunter
    // (or null when there is none or they are down).
    Unit StartTaunt(Unit taunter, int shield)
    {
        if (taunter == null || taunter.IsDead())
            return null;

        // Say plainly which side is affected.
        if (IsPartyMember(taunter))
            AddLog("(도발: 이번 라운드 적의 공격은 모두 " + taunter.unitName + "에게 향합니다)");
        else
            AddLog("(적의 도발: 이번 라운드 파티의 공격은 " + taunter.unitName + "만 노릴 수 있습니다)");

        if (shield > 0)
        {
            taunter.AddShield(shield);
            ShowShieldNumber(taunter, shield);
            BattleHUD hud = GetHUDFor(taunter);
            if (hud != null)
                hud.SetShield(taunter.Shield);
            AddLog("(" + taunter.unitName + "이(가) " + shield + "의 방어막을 얻었습니다)");
        }

        RefreshDamageEffectHUD(taunter); // shows the 도발 icon
        return taunter;
    }

    // True if "unit" is taunting this round (for the HUD tag).
    public bool IsTaunting(Unit unit)
    {
        return unit != null && (unit == partyTaunter || unit == enemyTaunter);
    }

    // The living taunter on the team that "actor"'s attacks are aimed at, or null.
    Unit TaunterAgainst(Unit actor)
    {
        Unit taunter = IsPartyMember(actor) ? enemyTaunter : partyTaunter;
        if (taunter == null || taunter.IsDead())
            return null;

        // A 매혹 beats a 도발: a charmed unit's attacks are not sent to its charmer.
        return IsCharmedAgainst(actor, taunter) ? null : taunter;
    }

    // 유혹: if the taunter "actor" must face this round forces the highest card,
    // the highest card in its hand aimed at the other team (null = not forced,
    // or it holds no such card).
    Card ForcedHighestCard(Unit actor)
    {
        Unit taunter = TaunterAgainst(actor);
        if (taunter == null)
            return null;

        bool forces = IsPartyMember(taunter) ? partyTauntForces : enemyTauntForces;
        if (!forces)
            return null;

        return actor.GetHand()
            .Where(c => c.IsAttack || c.effect.target == EffectTarget.Enemy)
            .OrderByDescending(c => c.number)
            .FirstOrDefault(); // FirstOrDefault = the first one, or null if none
    }

    // For 매혹 (CharmAbility): "attacker" may not attack "charmer" during the
    // NEXT round. Logged once per charm; the 매혹 icon shows on the attacker.
    public void Charm(Unit attacker, Unit charmer, string abilityName)
    {
        int round = RoundNumber + 1;

        Unit oldCharmer;
        int oldRound;
        bool already = charmedBy.TryGetValue(attacker, out oldCharmer) && oldCharmer == charmer
            && charmRound.TryGetValue(attacker, out oldRound) && oldRound == round;

        charmedBy[attacker] = charmer;
        charmRound[attacker] = round;

        if (!already)
            AddLog("(" + charmer.unitName + "의 " + abilityName + ": " + attacker.unitName + "은(는) 다음 라운드에 "
                + charmer.unitName + "을(를) 공격할 수 없습니다)");

        RefreshDamageEffectHUD(attacker);
    }

    // True if "attacker" is charmed by "target" THIS round (may not attack it).
    public bool IsCharmedAgainst(Unit attacker, Unit target)
    {
        Unit charmer;
        int round;
        return charmedBy.TryGetValue(attacker, out charmer) && charmer == target
            && charmRound.TryGetValue(attacker, out round) && round == RoundNumber;
    }

    // The unit "unit" is charmed by this round or next (for the status icon),
    // or null. "active" = this round (else it starts next round).
    Unit CharmerOf(Unit unit, out bool active)
    {
        active = false;
        Unit charmer;
        int round;
        if (!charmedBy.TryGetValue(unit, out charmer) || !charmRound.TryGetValue(unit, out round))
            return null;
        if (round < RoundNumber || charmer == null || charmer.IsDead())
            return null;

        active = (round == RoundNumber);
        return charmer;
    }

    // For effects: shows "choices" in the hand and waits until the player
    // clicks one, then hands it to "picked". Use it with "yield return".
    // (System.Action<Card> = "a function that takes a Card and returns nothing".)
    public IEnumerator PickCard(Unit user, List<Card> choices, string prompt, System.Action<Card> picked)
    {
        Card result = null;
        cardPickCallback = c => result = c;

        dialogueText.text = user.unitName + ", " + prompt;
        handDisplay.Show(choices);

        // Wait one frame at a time until a card is clicked.
        while (result == null)
            yield return null;

        cardPickCallback = null;
        handDisplay.Clear();
        picked(result);
    }

    // How an enemy picks its target. The CARD decides who is allowed: an attack
    // or Enemy effect goes to a living party member, an Ally effect to a living
    // enemy (its own side), a Self effect to itself. If the enemy has an Enemy
    // Behavior assigned, that behavior picks among them (for example the Bully
    // picks the one with the lowest HP). With no behavior, it picks randomly.
    // TAUNT: if a party member is taunting this round (they played 도발 last
    // round), cards aimed at the party go to them.
    Unit ChooseTargetFor(Unit enemy, Card card)
    {
        if (card.IsSelf)
            return enemy;

        Unit taunter = TaunterAgainst(enemy);
        if (!card.TargetsAllies && taunter != null)
            return taunter;

        List<Unit> candidates = card.TargetsAllies
            ? AliveEnemies()
            : AlivePartyMembers();

        // 매혹: leave out anyone this enemy may not attack this round (unless
        // nobody else is left to attack).
        if (!card.TargetsAllies)
        {
            List<Unit> allowed = candidates.FindAll(u => !IsCharmedAgainst(enemy, u));
            if (allowed.Count > 0)
                candidates = allowed;
        }

        // An effect may know its best target (Heal: the most hurt ally,
        // Shield: the weakest...). null = no preference.
        if (card.effect != null)
        {
            Unit best = card.effect.BestTargetFor(enemy, candidates, this);
            if (best != null)
                return best;
        }

        if (enemy.enemyBehavior != null)
            return enemy.enemyBehavior.ChooseTarget(enemy, candidates);

        return candidates[Random.Range(0, candidates.Count)];
    }

    // How an enemy picks which card to play, and then spends it. With a
    // behavior, its personality decides; without one, a random USEFUL card
    // (see EnemyBehavior.UsefulCards: no Heal when nobody is hurt...).
    Card ChooseCardFor(Unit enemy)
    {
        // The numbers its teammates already picked this round (they choose
        // one after another at the start of the round), so it can stay off
        // them and not cancel a teammate's card (see Avoid Ally Clash).
        List<int> allyNumbers = earlyEnemyChoices.Values
            .Where(a => a.actor != enemy)
            .Select(a => a.card.number)
            .ToList();

        Card card;

        // 유혹: the party's taunter forces every enemy to play its HIGHEST card
        // aimed at the party (the taunt then sends it to the taunter).
        Card forced = ForcedHighestCard(enemy);
        if (forced != null)
        {
            card = forced;
        }
        else if (enemy.enemyBehavior != null)
        {
            card = enemy.enemyBehavior.ChooseCard(enemy, AlivePartyMembers(), this, allyNumbers);
        }
        else
        {
            // No behavior: a random useful card, off its teammates' numbers.
            List<Card> choices = EnemyBehavior.AvoidNumbers(EnemyBehavior.UsefulCards(enemy, this), allyNumbers);
            card = choices[Random.Range(0, choices.Count)];
        }

        // ChooseCard spends the card from the hand. It returns false if the
        // card wasn't in the hand, and then we fall back to a random one.
        if (enemy.ChooseCard(card))
            return card;

        return enemy.ChooseRandomCard();
    }

    // ---------- STEP 3: RESOLVE ----------

    // Plays out one whole round. It's a coroutine so it can pause between
    // attacks and the player can follow what's happening.
    IEnumerator ResolveRound()
    {
        state = BattleState.RESOLVE;

        // This list will hold every attack planned for this round.
        List<BattleAction> actions = new List<BattleAction>();

        // DEV ONLY: the party skipped this round (see DevSkipRound).
        bool partySkips = devSkipRound;
        devSkipRound = false;

        // A) Each living party member plays the card they picked on the target they clicked.
        foreach (Unit member in playerParty)
        {
            if (member.IsDead() || partySkips)
                continue;

            actions.Add(new BattleAction
            {
                actor = member,
                target = member.ChosenTarget,
                card = member.ChosenCard
            });
        }

        // B) Each living enemy's card and target. They were chosen at the start
        // of the round (ChooseEnemyCardsEarly); one that wasn't standing then
        // (revived since) picks now: its card first, then a target that fits it
        // (an enemy Attack goes at the party, an enemy Heal goes to its own side).
        // It uses its personality (Enemy Behavior) if it has one, or random if not.
        foreach (Unit enemy in enemyParty)
        {
            if (enemy.IsDead())
                continue;

            // Chosen at the start of the round.
            // (TryGetValue = "is it in the dictionary? if so, give it to me".)
            BattleAction early;
            if (earlyEnemyChoices.TryGetValue(enemy, out early))
            {
                actions.Add(early);
                continue;
            }

            Card card = ChooseCardFor(enemy);
            Unit target = ChooseTargetFor(enemy, card);

            actions.Add(new BattleAction
            {
                actor = enemy,
                target = target,
                card = card
            });
        }

        // Boosts waiting from last round (속임수 on a card that had already
        // played, see BoostNextCard) go onto this round's cards now.
        foreach (BattleAction action in actions)
        {
            int waiting;
            if (pendingCardBoosts.TryGetValue(action.actor, out waiting))
            {
                pendingCardBoosts.Remove(action.actor);
                AddLog("(" + action.actor.unitName + "의 카드 숫자가 " + action.card.number + " → " +
                    (action.card.number + waiting) + "(으)로 올랐습니다)");
                action.card = BoostedCopy(action.card, waiting);
            }
        }

        // C) SORT by card number, lowest first. Lower number = faster.
        // (The WHIFF RULE is checked later, in D, just before each number's
        // cards play. See MarkClashes.)
        List<BattleAction> orderedActions = actions.OrderBy(a => a.card.number).ToList();

        // Remembered while the round plays, so BoostNextCard can change a card
        // that hasn't played yet (and put the rest back in order).
        roundActions = orderedActions;

        // The card number whose clashes were checked last (see D).
        int clashCheckedNumber = int.MinValue;

        // Remembers which clashes we've already announced, so each clash is
        // written to the log only once (not once per attacker).
        HashSet<BattleAction> loggedWhiffGroups = new HashSet<BattleAction>();

        // D) PLAY OUT the attacks one at a time, fastest first.
        // (A "for" loop with a position, instead of foreach, because 속임수 may
        // re-sort the cards AFTER the current one while the round plays.)
        for (roundIndex = 0; roundIndex < orderedActions.Count; roundIndex++)
        {
            BattleAction action = orderedActions[roundIndex];

            // The first card of a new number: decide its clashes NOW, not at
            // the start of the round, so things that changed earlier this
            // round count (e.g. 그림자 dropping to 불굴 HP before his card).
            if (action.card.number != clashCheckedNumber)
            {
                clashCheckedNumber = action.card.number;
                MarkClashes(orderedActions, clashCheckedNumber);
            }

            // The attacker was knocked out earlier this round, so it never
            // gets to attack. (This is the "faster attack kills the slower
            // one" rule.)
            if (action.actor.IsDead())
                continue;

            // The timing card shows which number is playing now.
            ShowTiming(action.card.number);

            // This card was cancelled by a same-number clash. Checked BEFORE the
            // target, so a clash is always announced, even when the card's
            // target has already fallen.
            if (action.whiffed)
            {
                // Announce each clash only once.
                if (!loggedWhiffGroups.Contains(action))
                {
                    int number = action.card.number;

                    // Find everyone who clashed on this same number.
                    var collidingGroup = orderedActions.Where(a => a.card.number == number && a.whiffed);
                    string names = string.Join(", ", collidingGroup.Select(a => a.actor.unitName));
                    dialogueText.text = "카드가 서로 충돌하여 무효화되었습니다!";

                    if (collidingGroup.Count() >= 2)
                        AddLog("(" + names + "이(가) 모두 " + number + "번을 선택하여 카드가 취소되었습니다)");
                    else
                        AddLog("(" + names + "의 " + number + "번 카드가 충돌로 취소되었습니다)");

                    // Cards with this number that an artifact or ability saved from the clash.
                    var savedFromClash = orderedActions.Where(a => a.card.number == number && !a.whiffed);
                    if (savedFromClash.Any())
                    {
                        string savedNames = string.Join(", ", savedFromClash.Select(a => a.actor.unitName));
                        AddLog("(" + savedNames + "의 카드는 충돌을 무시하고 그대로 냅니다)");
                    }

                    // Mark all of them as already announced.
                    foreach (var a in collidingGroup)
                        loggedWhiffGroups.Add(a);

                    // Animate the clash: every unit involved rushes to the
                    // middle of the battlefield, they bump ("충돌!" pops up
                    // over each), and they are knocked back home.
                    if (AnimationsOn)
                    {
                        List<Unit> clashingUnits = collidingGroup
                            .Where(x => !x.actor.IsDead())
                            .Select(x => x.actor)
                            .ToList();

                        yield return battleAnimator.PlayWhiff(clashingUnits, BattlefieldCenter(), () =>
                        {
                            foreach (Unit unit in clashingUnits)
                                ShowFloatingNumber(unit, whiffFloatingText, whiffTextColor);
                        });
                    }

                    yield return new WaitForSeconds(1.5f);
                }
                continue; // no damage for a cancelled attack
            }

            // TAUNT: a card aimed at the other team goes to that team's taunter,
            // if someone there is taunting this round (from a 도발 played last
            // round, so it catches every card of this round, fast or slow).
            if (!action.card.TargetsAllies)
            {
                Unit taunter = TaunterAgainst(action.actor);
                if (taunter != null && action.target != taunter)
                {
                    AddLog("(도발: " + action.actor.unitName + "의 " + action.card.EffectName
                        + "이(가) " + taunter.unitName + "에게 향합니다)");
                    action.target = taunter;
                }
            }

            // The target was already defeated earlier this round, so there's
            // nothing left to hit. (Unless the effect doesn't need its target,
            // like 전체 공격, which hits everyone still standing.)
            bool needsTarget = action.card.IsAttack || action.card.effect.NeedsLivingTarget;
            if (needsTarget && action.target.IsDead())
            {
                string actorName = action.actor.unitName;

                if (action.card.IsAttack)
                    Announce(actorName + "의 공격이 대상을 찾지 못했습니다!",
                        "(" + actorName + "의 공격이 빗나갔습니다 - 대상이 이미 쓰러짐)");
                else
                    Announce(actorName + "의 " + action.card.EffectName + " 대상이 이미 쓰러졌습니다!",
                        "(" + actorName + "의 " + action.card.EffectName + "이(가) 실패했습니다 - 대상이 이미 쓰러짐)");

                yield return new WaitForSeconds(1f);
                continue; // skip to the next card
            }

            // Carry out the card: an attack deals damage, an effect does its thing.
            yield return PlayCard(action.actor, action.target, action.card);

            // After every hit, check whether the battle just ended.
            if (AliveEnemies().Count == 0)
            {
                EndBattle(true);  // all enemies down = you win
                yield break;      // stop resolving
            }

            if (AlivePartyMembers().Count == 0)
            {
                EndBattle(false); // whole party down = you lose
                yield break;
            }
        }

        // Every card has played: the timing card goes away until next round.
        roundActions = null;
        HideTiming();

        // The "round end" moment for every ability (e.g. 꽃잎 healing the boss
        // or hurting the party). It can knock units out, so check again.
        foreach (Unit unit in AllUnits().ToList())
        {
            if (unit.ability != null && !unit.IsDead())
                yield return unit.ability.OnRoundEnd(unit, this);
        }

        if (AliveEnemies().Count == 0)
        {
            EndBattle(true);
            yield break;
        }

        if (AlivePartyMembers().Count == 0)
        {
            EndBattle(false);
            yield break;
        }

        // Everyone has acted and nobody has won yet. Shields stay and stack from
        // round to round, but lose a part of themselves now (set in the
        // developer options; 100% = the old "gone every round" rule).
        DecayAllShields(GameSettings.ShieldDecayPercent);

        // A taunt only lasts one round too. (Taunts played THIS round are
        // waiting in pending...Taunter and start in BeginSelectionPhase.)
        partyTaunter = null;
        enemyTaunter = null;
        partyTauntForces = false;
        enemyTauntForces = false;

        // Every 표식 counts down a round. The HUDs are redrawn just below.
        TickMarks();

        // Damage Up / Down count down by one round.
        TickDamageEffects();

        // Start the next round.
        BeginSelectionPhase();
    }

    // ---------- PLAYING OUT ONE HIT, HEAL, SHIELD... ----------
    // Every Apply* method below follows the same pattern:
    //   1. write what happens (main box + log),
    //   2. play the animation, which calls "apply" at the moment of impact
    //      (or, with no Battle Animator, just call "apply" right away),
    //   3. pause so the player can read it (see ReadingPause).

    // True when attack/heal/shield/clash animations should play: there is an
    // animator AND the 애니메이션 건너뛰기 option is off (see GameSettings).
    // (Falling and getting back up always play: they change how units look.)
    public bool AnimationsOn => battleAnimator != null && !GameSettings.SkipAnimations;

    // Step 2 of the pattern. "animation" is a function that STARTS the
    // animation, so it is only called when there is an animator (calling
    // battleAnimator.PlayHeal(...) with no animator would be an error).
    // (System.Func<IEnumerator> = "a function that takes nothing and returns
    // a coroutine".)
    IEnumerator AnimateOrApply(System.Func<IEnumerator> animation, System.Action apply)
    {
        if (AnimationsOn)
            yield return animation(); // the animation calls "apply" itself
        else
            apply();                  // no animator: apply it right away
    }

    // Step 3 of the pattern: a pause so the player can read the message.
    // Shorter when an animation already took up some of the time.
    WaitForSeconds ReadingPause()
    {
        // x the 메시지 대기 시간 option (짧게 0.5 / 보통 1 / 길게 1.5).
        return new WaitForSeconds((battleAnimator != null ? 1f : 1.5f) * GameSettings.MessageTime);
    }

    // Deals one attack: shows the message, plays the animation, subtracts HP at
    // the moment of impact, and updates the HP bar.
    // Public so attack EFFECTS (관통, 흡혈 공격, 전체 공격) can use it too.
    //   ignoreShield = true: the defender's shield is skipped (관통)
    //   onDealt      = optional: told how much damage got past the shield
    //                  (흡혈 공격 heals by that much)
    public IEnumerator ApplyAttack(Unit attacker, Unit defender, int strength,
        bool ignoreShield = false, System.Action<int> onDealt = null)
    {
        // The strength, changed by the attacker's Damage Up / Down (if any).
        int damage = ModifiedDamage(attacker, defender, strength);

        // A short note for the log when the damage was changed, like " [강화]".
        string effectNote = DamageEffectNote(attacker, defender);
        if (ignoreShield && defender.Shield > 0)
            effectNote += " [방어막 무시]";

        // The defender's shield soaks up damage first. Work out how much it will
        // block and how much gets through.
        int blocked = ignoreShield ? 0 : Mathf.Min(defender.Shield, damage);
        int dealt = damage - blocked;
        bool fullyBlocked = (dealt == 0);

        if (fullyBlocked)
        {
            Announce(defender.unitName + "의 방어막이 " + attacker.unitName + "의 공격을 모두 막았습니다!",
                "(" + defender.unitName + "의 방어막이 " + attacker.unitName +
                "의 공격(" + damage + ")을 모두 막았습니다" + effectNote + ")");
        }
        else
        {
            // If the shield blocked part of it, say how much.
            string blockedNote = (blocked > 0) ? " (방어막이 " + blocked + " 막음)" : "";

            Announce(attacker.unitName + "이(가) " + defender.unitName + "에게 " + dealt + "의 피해를 입혔습니다!" + blockedNote,
                "(" + attacker.unitName + "이(가) " + defender.unitName +
                "에게 " + dealt + "의 피해를 입혔습니다" + blockedNote + effectNote + ")");
        }

        // Lunge, hit, react. The damage lands at the moment of impact. A shield
        // soaks up part or all of it (that happens inside Unit.TakeDamage).
        System.Action apply = () =>
        {
            defender.TakeDamage(damage, ignoreShield);
            RefreshHUD(defender);
            ShowHitNumber(defender, dealt, blocked);
        };

        yield return AnimateOrApply(
            () => battleAnimator.PlayAttack(attacker, defender, GetHUDFor(attacker), GetHUDFor(defender),
                apply, fullyBlocked),
            apply);

        // The attacker's ability may react to the hit (e.g. 트릭스터's 간파).
        if (attacker.ability != null)
            attacker.ability.OnAttackHit(attacker, defender, this);

        // Every standing unit's ability hears about every hit (e.g. 사냥꾼: any
        // party attack leaves a 표식).
        foreach (Unit owner in AllUnits())
        {
            if (owner.ability != null && !owner.IsDead())
                owner.ability.OnAnyAttackHit(owner, attacker, defender, this);
        }

        yield return AfterDamage(defender);
        yield return ShowFallIfDown(defender);

        if (onDealt != null)
            onDealt(dealt);

        // Artifacts that react to the hit: the attacker's (e.g. 흡혈), then the
        // defender's when the hit came from the other team (e.g. 가시).
        foreach (Artifact artifact in ArtifactsFor(attacker))
            yield return artifact.OnDealtDamage(attacker, defender, dealt, this);

        if (IsPartyMember(attacker) != IsPartyMember(defender))
        {
            foreach (Artifact artifact in ArtifactsFor(defender))
                yield return artifact.OnHitByAttack(defender, attacker, dealt, this);
        }

        yield return ReadingPause();
    }

    // After "unit" took damage: its ability's OnDamaged moment (e.g. 꽃잎),
    // only while it still stands.
    IEnumerator AfterDamage(Unit unit)
    {
        if (unit.ability != null && !unit.IsDead())
            yield return unit.ability.OnDamaged(unit, this);
    }

    // If "unit" was just knocked out, it falls: it tips over, sinks and fades
    // away, and its info panel goes grey.
    IEnumerator ShowFallIfDown(Unit unit)
    {
        if (!unit.IsDead())
            yield break;

        Announce(unit.unitName + "이(가) 쓰러졌습니다!", "(" + unit.unitName + "이(가) 쓰러졌습니다)");

        BattleHUD defeatedHUD = GetHUDFor(unit);

        if (battleAnimator != null)
            yield return battleAnimator.PlayDeath(unit, defeatedHUD);
        else if (defeatedHUD != null)
            defeatedHUD.SetDefeated(true); // no animator: at least grey the panel

        // Abilities may react, even those of fallen units (e.g. 위대한 어머니
        // brings the unit back). ".ToList()" makes a copy of the list first.
        foreach (Unit owner in AllUnits().ToList())
        {
            if (owner.ability != null)
                yield return owner.ability.OnUnitKnockedOut(owner, unit, this);

            if (!unit.IsDead())
                break; // already brought back: nobody else needs to react
        }
    }

    // ONCE-PER-BATTLE abilities: the units whose ability has been used up in
    // this battle. Kept here, not in the ability asset (one asset can sit on
    // many units). A new battle loads the scene again, so it starts empty.
    private HashSet<Unit> usedAbilities = new HashSet<Unit>();

    public bool HasUsedAbility(Unit owner)
    {
        return usedAbilities.Contains(owner);
    }

    public void MarkAbilityUsed(Unit owner)
    {
        usedAbilities.Add(owner);
    }

    // A number each unit's ability can count with during this battle (e.g.
    // 형태 변화 adds up the numbers of the cards played). Starts at 0.
    private Dictionary<Unit, int> abilityCounters = new Dictionary<Unit, int>();

    public int AbilityCounter(Unit owner)
    {
        int value;
        return abilityCounters.TryGetValue(owner, out value) ? value : 0;
    }

    // Adds "amount" to the owner's counter and returns the new total.
    public int AddAbilityCounter(Unit owner, int amount)
    {
        int total = AbilityCounter(owner) + amount;
        abilityCounters[owner] = total;
        return total;
    }

    // Brings a knocked-out unit back with "hp" HP (never above max HP).
    //   reviver = who did it, reason = what did it (for the log)
    public IEnumerator ReviveUnit(Unit reviver, Unit target, int hp, string reason)
    {
        if (!target.IsDead())
            yield break;

        // At least 1 HP (or it would still be down), at most max HP.
        // Mathf.Clamp(x, min, max) keeps x between min and max.
        int newHP = Mathf.Clamp(hp, 1, target.maxHP);

        string message = reason + ": " + reviver.unitName + "이(가) " + target.unitName + "을(를) 되살렸습니다";
        Announce(message + "!", "(" + message + ", 체력 " + newHP + ")");

        target.Heal(newHP); // currentHP is 0, so this sets it to newHP
        ShowHealNumber(target, newHP);
        RefreshHUD(target);

        BattleHUD hud = GetHUDFor(target);
        if (battleAnimator != null)
            yield return battleAnimator.PlayRevive(target, hud);
        else if (hud != null)
            hud.SetDefeated(false);

        yield return ReadingPause();
    }

    // Damage that is NOT an attack (e.g. 가시 hitting back): no 강화/약화,
    // no abilities or artifacts set off by it. A shield still soaks it up.
    //   source = whose it is, reason = what caused it (for the log)
    public IEnumerator ApplyDirectDamage(Unit source, Unit target, int amount, string reason)
    {
        int blocked = Mathf.Min(target.Shield, amount);
        int dealt = amount - blocked;
        string blockedNote = (blocked > 0) ? " (방어막이 " + blocked + " 막음)" : "";

        string message = reason + ": " + target.unitName + "이(가) " + dealt + "의 피해를 입었습니다";
        Announce(message + "!" + blockedNote, "(" + message + blockedNote + ")");

        target.TakeDamage(amount);
        RefreshHUD(target);
        ShowHitNumber(target, dealt, blocked);

        // A short shake and flash on the one who got hurt.
        if (AnimationsOn)
            yield return battleAnimator.PlayClash(new List<Unit> { target });

        yield return AfterDamage(target);
        yield return ShowFallIfDown(target);
        yield return ReadingPause();
    }

    // A unit PAYS HP (e.g. 피의 대가): it loses "amount" HP straight away, NOT
    // stopped by its shield, but never below 1 HP (paying can't knock it out).
    // Does nothing at 1 HP. Like any HP loss it can set off OnDamaged abilities.
    public IEnumerator LoseHP(Unit unit, int amount, string reason)
    {
        int lost = Mathf.Min(amount, unit.currentHP - 1);
        if (lost <= 0)
            yield break;

        unit.currentHP -= lost;
        Announce(reason + ": " + unit.unitName + "이(가) 체력을 " + lost + " 잃었습니다!",
            "(" + reason + ": " + unit.unitName + "이(가) 체력을 " + lost + " 잃었습니다)");
        RefreshHUD(unit);
        ShowHitNumber(unit, lost, 0);

        if (AnimationsOn)
            yield return battleAnimator.PlayClash(new List<Unit> { unit });

        yield return AfterDamage(unit);
        yield return ReadingPause();
    }

    // Plays one heal: restores HP (never above max HP) at the moment of impact.
    public IEnumerator ApplyHeal(Unit healer, Unit target, int amount)
    {
        string message = healer.unitName + "이(가) " + target.unitName + "을(를) " + amount + "만큼 치료했습니다";
        Announce(message + "!", "(" + message + ")");

        System.Action apply = () =>
        {
            int before = target.currentHP;
            target.Heal(amount);
            RefreshHUD(target);
            ShowHealNumber(target, target.currentHP - before);
        };

        yield return AnimateOrApply(
            () => battleAnimator.PlayHeal(target, GetHUDFor(healer), GetHUDFor(target), apply),
            apply);

        yield return ReadingPause();
    }

    // ---------- FLOATING NUMBERS ----------

    // Pops a number up over "unit" (if Show Floating Numbers is ticked).
    // Public so effects, abilities and artifacts can use it too.
    public void ShowFloatingNumber(Unit unit, string label, Color color)
    {
        if (!showFloatingNumbers || unit == null)
            return;

        RectTransform canvasRoot = UIBuilder.FindCanvasRoot(this);
        if (canvasRoot == null)
            return;

        FloatingNumber.Create(unit, canvasRoot, label, color, dialogueText != null ? dialogueText.font : null,
            floatingNumberSize, floatingNumberRise, floatingNumberTime, floatingNumberOffset);
    }

    // A hit: "-5" for HP lost, or "막음" when a shield stopped all of it.
    public void ShowHitNumber(Unit unit, int dealt, int blocked)
    {
        if (dealt > 0)
            ShowFloatingNumber(unit, "-" + dealt, damageNumberColor);
        else if (blocked > 0)
            ShowFloatingNumber(unit, "막음", blockedNumberColor);
        else
            ShowFloatingNumber(unit, "0", blockedNumberColor);
    }

    // HP restored: "+3" (the HP really gained, so healing at full HP shows +0).
    public void ShowHealNumber(Unit unit, int healed)
    {
        ShowFloatingNumber(unit, "+" + healed, healNumberColor);
    }

    // A shield gained: "방어막 +4".
    public void ShowShieldNumber(Unit unit, int amount)
    {
        ShowFloatingNumber(unit, "방어막 +" + amount, shieldNumberColor);
    }

    // Plays one shield: adds to the target's shield (shields stack) at the
    // moment of impact.
    public IEnumerator ApplyShield(Unit giver, Unit target, int amount)
    {
        string message = giver.unitName + "이(가) " + target.unitName + "에게 " + amount + "의 방어막을 씌웠습니다";
        Announce(message + "!", "(" + message + ")");

        System.Action apply = () =>
        {
            target.AddShield(amount);
            RefreshHUD(target);
            ShowShieldNumber(target, amount);
        };

        yield return AnimateOrApply(
            () => battleAnimator.PlayShield(target, GetHUDFor(giver), GetHUDFor(target), apply),
            apply);

        yield return ReadingPause();
    }

    // Plays one 강화 (isUp = true) or 약화 (isUp = false) on the target for
    // "rounds" rounds (this round included).
    public IEnumerator ApplyDamageEffect(Unit giver, Unit target, bool isUp, int rounds)
    {
        // Shown as a percentage: 1.5 becomes "150%". Mathf.RoundToInt turns a
        // decimal number into a whole number.
        int percent = Mathf.RoundToInt((isUp ? damageUpMultiplier : damageDownMultiplier) * 100f);
        string message = giver.unitName + "이(가) " + target.unitName + "의 공격력을 " + rounds +
            "라운드 동안 " + percent + "%로 " + (isUp ? "높였습니다" : "낮췄습니다");
        Announce(message + "!", "(" + message + ")");

        System.Action apply = () =>
        {
            if (isUp)
                target.AddDamageUp(rounds);
            else
                target.AddDamageDown(rounds);

            RefreshDamageEffectHUD(target);
        };

        yield return AnimateOrApply(
            () => battleAnimator.PlayDamageEffect(target, GetHUDFor(giver), GetHUDFor(target), isUp, apply),
            apply);

        yield return ReadingPause();
    }

    // The damage an attack really deals: the card's strength times the
    // attacker's Damage Up and/or Damage Down, the attacker's ability (damage
    // dealt) and the defender's ability (damage taken). Everything is
    // multiplied first and rounded once at the end. Halves round UP (1.5
    // becomes 2, 4.5 becomes 5). ("+ 0.5f" then rounding down is a simple way
    // to round half up. Unity's Mathf.RoundToInt rounds 2.5 to 2, which would
    // feel random to the player.)
    int ModifiedDamage(Unit attacker, Unit defender, int baseDamage)
    {
        float damage = baseDamage;

        if (attacker.DamageUpRounds > 0)
            damage *= damageUpMultiplier;

        if (attacker.DamageDownRounds > 0)
            damage *= damageDownMultiplier;

        if (attacker.ability != null)
            damage *= attacker.ability.DamageDealtMultiplier(attacker, this);

        if (defender.ability != null)
            damage *= defender.ability.DamageTakenMultiplier(defender, this);

        // Abilities that change attacks they are not part of (e.g. 꽃잎).
        foreach (Unit unit in AllUnits())
        {
            if (unit.ability != null)
                damage *= unit.ability.AnyDamageMultiplier(unit, attacker, defender, this);
        }

        // Flat bonuses from abilities (e.g. 사냥꾼: +2 on a marked enemy) are
        // added AFTER the multipliers and the rounding.
        return Mathf.FloorToInt(damage + 0.5f) + AbilityBonusDamage(attacker, defender);
    }

    // A note for the battle log saying what changed an attack, like
    // " [강화, 애니무스]". The attacker's effects and ability come first, then
    // the defender's ability. Abilities are only named when they changed it.
    string DamageEffectNote(Unit attacker, Unit defender)
    {
        List<string> notes = new List<string>();

        if (attacker.DamageUpRounds > 0) notes.Add("강화");
        if (attacker.DamageDownRounds > 0) notes.Add("약화");

        if (attacker.ability != null && attacker.ability.DamageDealtMultiplier(attacker, this) != 1f)
            notes.Add(AbilityLabel(attacker));

        if (defender.ability != null && defender.ability.DamageTakenMultiplier(defender, this) != 1f)
            notes.Add(AbilityLabel(defender));

        // Each ability that added flat damage, like "사냥꾼 +2" or "광전사 +4",
        // or multiplied an attack it is not part of (like "꽃잎").
        foreach (Unit unit in AllUnits())
        {
            if (unit.ability == null)
                continue;

            if (unit.ability.AnyDamageMultiplier(unit, attacker, defender, this) != 1f)
                notes.Add(unit.ability.abilityName);

            int bonus = unit.ability.BonusDamage(unit, attacker, defender, this);
            if (bonus > 0)
                notes.Add(unit.ability.abilityName + " +" + bonus);
        }

        return notes.Count > 0 ? " [" + string.Join(", ", notes) + "]" : "";
    }

    // What to call a unit's ability in the log: its shown name (like the
    // current form), or else the ability's own name.
    string AbilityLabel(Unit unit)
    {
        string shown = unit.ability.ShownName(unit, this);
        return string.IsNullOrEmpty(shown) ? unit.ability.abilityName : shown;
    }

    // Counts one round off every unit's Damage Up / Down and updates the HUDs.
    // Runs at the end of each round.
    void TickDamageEffects()
    {
        foreach (Unit unit in AllUnits())
        {
            unit.TickDamageEffects();
            RefreshDamageEffectHUD(unit);
        }
    }

    // Redraws what a unit's effects look like: the name its ability gives it
    // (like its form) on its panel, and the status icons over its head
    // (강화, 약화, 표식, 도발). Public so an ability can redraw it when its shown
    // name changes in the middle of a round (e.g. a form change).
    public void RefreshDamageEffectHUD(Unit unit)
    {
        BattleHUD hud = GetHUDFor(unit);
        if (hud != null)
        {
            if (unit.ability != null)
                hud.SetShownName(unit.ability.ShownName(unit, this), unit.ability.HudNote(unit, this));
            else
                hud.SetShownName("", "");
        }

        // Next to the name on the panel (the normal way), or over the head.
        if (!statusIconsOverHead && hud != null)
        {
            hud.SetStatuses(StatusesOf(unit));
            return;
        }

        StatusIconRow row = StatusRowFor(unit);
        if (row != null)
            row.Show(StatusesOf(unit));
    }

    // The unit's status icon row (made the first time), or null without a Canvas.
    StatusIconRow StatusRowFor(Unit unit)
    {
        StatusIconRow row;
        if (statusRows.TryGetValue(unit, out row) && row != null)
            return row;

        RectTransform canvasRoot = UIBuilder.FindCanvasRoot(this);
        if (canvasRoot == null)
            return null;

        row = StatusIconRow.Create(unit, canvasRoot, dialogueText != null ? dialogueText.font : null,
            statusIconSize, statusIconOffset);
        statusRows[unit] = row;
        return row;
    }

    // Everything that is on "unit" right now, as status icons (hover text in Korean).
    List<StatusIconRow.Status> StatusesOf(Unit unit)
    {
        List<StatusIconRow.Status> list = new List<StatusIconRow.Status>();

        if (unit.DamageUpRounds > 0)
            list.Add(new StatusIconRow.Status
            {
                key = "up" + unit.DamageUpRounds,
                icon = damageUpIcon,
                color = new Color(1f, 0.6f, 0.2f),
                letter = "강",
                count = unit.DamageUpRounds.ToString(),
                tooltip = "<b>강화</b>  (" + unit.DamageUpRounds + "라운드 남음)\n공격 피해가 "
                    + Mathf.RoundToInt(damageUpMultiplier * 100f) + "%가 됩니다."
            });

        if (unit.DamageDownRounds > 0)
            list.Add(new StatusIconRow.Status
            {
                key = "down" + unit.DamageDownRounds,
                icon = damageDownIcon,
                color = new Color(0.7f, 0.5f, 1f),
                letter = "약",
                count = unit.DamageDownRounds.ToString(),
                tooltip = "<b>약화</b>  (" + unit.DamageDownRounds + "라운드 남음)\n공격 피해가 "
                    + Mathf.RoundToInt(damageDownMultiplier * 100f) + "%가 됩니다."
            });

        // 표식: how many, and when the next one falls off.
        int markCount = MarkCount(unit);
        if (markCount > 0)
        {
            int soonest = MarkSoonestRoundsLeft(unit);
            string tooltip = "<b>표식</b> ×" + markCount + "\n다음 표식이 사라지기까지 " + soonest + "라운드";

            // What the 표식 do here: each 사냥꾼 in the battle adds its bonus.
            // ("as" gives the ability as a HunterAbility, or null if it is another kind.)
            foreach (Unit other in AllUnits())
            {
                HunterAbility hunter = other.ability as HunterAbility;
                if (hunter != null && IsPartyMember(other) != IsPartyMember(unit))
                    tooltip += "\n" + hunter.abilityName + ": " + other.unitName + "의 팀이 공격하면 피해 +"
                        + (hunter.bonusPerStack * markCount);
            }

            list.Add(new StatusIconRow.Status
            {
                key = "mark" + markCount + "_" + soonest,
                icon = markIcon,
                color = new Color(1f, 0.35f, 0.3f),
                letter = "표",
                count = markCount.ToString(),
                tooltip = tooltip
            });
        }

        // 매혹: this unit may not attack its charmer this round (solid icon),
        // or from next round (see-through icon).
        bool charmActive;
        Unit charmer = CharmerOf(unit, out charmActive);
        if (charmer != null)
            list.Add(new StatusIconRow.Status
            {
                key = charmActive ? "charm" : "charmNext",
                icon = charmIcon,
                color = new Color(1f, 0.45f, 0.75f, charmActive ? 1f : 0.5f),
                letter = "매",
                count = "",
                tooltip = charmActive
                    ? "<b>매혹</b>\n이번 라운드 " + charmer.unitName + "을(를) 공격할 수 없습니다."
                    : "<b>매혹 예정</b>\n다음 라운드에 " + charmer.unitName + "을(를) 공격할 수 없습니다."
            });

        if (IsTaunting(unit))
            list.Add(new StatusIconRow.Status
            {
                key = "taunt",
                icon = tauntIcon,
                color = new Color(0.3f, 0.6f, 1f),
                letter = "도",
                count = "",
                tooltip = IsPartyMember(unit)
                    ? "<b>도발</b>\n이번 라운드 적의 공격은 모두 " + unit.unitName + "에게 향합니다."
                        + (partyTauntForces ? "\n적은 가장 높은 공격 카드를 내야 합니다." : "")
                    : "<b>도발</b>\n이번 라운드 파티의 공격은 " + unit.unitName + "만 노릴 수 있습니다."
            });
        else if (IsTauntPending(unit))
            list.Add(new StatusIconRow.Status
            {
                key = "tauntNext",
                icon = tauntIcon,
                color = new Color(0.3f, 0.6f, 1f, 0.5f), // see-through = not yet
                letter = "도",
                count = "",
                tooltip = "<b>도발 예정</b>\n다음 라운드에 도발합니다: 상대 팀의 공격을 모두 받아내고, 그 라운드 시작에 방어막을 얻습니다."
            });

        return list;
    }

    // For the 속임수 effect (BoostCardEffect): "target"'s next card that hasn't
    // played yet gets +"amount" on its number (stronger, but later). If its
    // card this round is still waiting, that card changes now and the cards
    // still to play are put back in order; otherwise (already played, or it
    // is the user's own card) the boost waits for its card next round.
    public IEnumerator BoostNextCard(Unit user, Unit target, int amount)
    {
        // Find the target's card among the ones still to play this round.
        int found = -1;
        if (roundActions != null && target != user)
        {
            for (int i = roundIndex + 1; i < roundActions.Count; i++)
            {
                if (roundActions[i].actor == target && !roundActions[i].whiffed)
                {
                    found = i;
                    break;
                }
            }
        }

        if (found >= 0)
        {
            BattleAction action = roundActions[found];
            int before = action.card.number;
            action.card = BoostedCopy(action.card, amount);

            // Put the cards still to play back in order by number. (OrderBy
            // keeps cards with the same number in their old order.)
            List<BattleAction> rest = roundActions.Skip(roundIndex + 1).OrderBy(a => a.card.number).ToList();
            roundActions.RemoveRange(roundIndex + 1, rest.Count);
            roundActions.AddRange(rest);

            Announce(user.unitName + "의 속임수! " + target.unitName + "의 카드가 " + before + " → " +
                action.card.number + "(으)로 바뀌었습니다!",
                "(" + user.unitName + "의 속임수: " + target.unitName + "의 이번 라운드 카드 " + before + " → " +
                action.card.number + ")");
        }
        else
        {
            int waiting;
            pendingCardBoosts.TryGetValue(target, out waiting);
            pendingCardBoosts[target] = waiting + amount;

            Announce(user.unitName + "의 속임수! " + target.unitName + "의 다음 라운드 카드 숫자가 " +
                amount + " 오릅니다!",
                "(" + user.unitName + "의 속임수: " + target.unitName + "의 다음 라운드 카드 +" + amount + ")");
        }

        ShowFloatingNumber(target, "숫자 +" + amount, new Color(0.75f, 0.6f, 1f));

        BattleHUD hud = GetHUDFor(target);
        if (AnimationsOn)
            yield return battleAnimator.PlayDamageEffect(target, GetHUDFor(user), hud, true, null);

        yield return ReadingPause();
    }

    // A copy of "card" with its number raised by "amount" (same effect and
    // frame, so the deck itself never changes).
    Card BoostedCopy(Card card, int amount)
    {
        Card copy = new Card(card.number + amount, card.effect);
        copy.frameIndex = card.frameIndex;
        return copy;
    }

    // The middle of the battlefield, in the world: halfway between the middle
    // of the party and the middle of the enemies (standing ones; if a side
    // has nobody standing, every unit counts). Used by the whiff animation.
    Vector3 BattlefieldCenter()
    {
        List<Unit> party = AlivePartyMembers().Count > 0 ? AlivePartyMembers() : playerParty;
        List<Unit> enemies = AliveEnemies().Count > 0 ? AliveEnemies() : enemyParty;

        if (party.Count == 0 || enemies.Count == 0)
            return Vector3.zero;

        return (MiddleOf(party) + MiddleOf(enemies)) / 2f;
    }

    // The average position of some units.
    Vector3 MiddleOf(List<Unit> units)
    {
        Vector3 sum = Vector3.zero;
        foreach (Unit unit in units)
            sum += unit.transform.position;
        return sum / units.Count;
    }

    // Shows "number" on the timing card (made the first time). Does nothing
    // when Show Timing Card is off or there is no Canvas.
    void ShowTiming(int number)
    {
        if (!showTimingCard)
            return;

        if (timingCard == null)
        {
            RectTransform canvasRoot = UIBuilder.FindCanvasRoot(this);
            if (canvasRoot == null)
                return;

            timingCard = TimingCard.Create(canvasRoot, timingCardBelow,
                UIBuilder.FontOrDefault(dialogueText != null ? dialogueText.font : null),
                timingCardSize, timingCardGap, timingCardColor, timingCardCaption);
        }

        timingCard.Show(number);
    }

    void HideTiming()
    {
        if (timingCard != null)
            timingCard.Hide();
    }

    // Every shield on both sides loses "percent" % of itself (rounded so the
    // shield keeps the whole number below: 5 at 50% keeps 2). Runs at the end
    // of each round.
    void DecayAllShields(int percent)
    {
        if (percent <= 0)
            return;

        bool anyShrank = false;
        foreach (Unit unit in AllUnits())
        {
            if (unit.Shield <= 0)
                continue;

            int keep = Mathf.FloorToInt(unit.Shield * (100 - percent) / 100f);
            unit.SetShield(keep);
            RefreshHUD(unit);
            anyShrank = true;
        }

        if (anyShrank)
            AddLog("(라운드 종료: 모든 방어막이 " + percent + "% 줄었습니다)");
    }

    // ---------- DEV ONLY: INSTANT WIN (remove before release) ----------

    // Builds the "[개발] 즉시 승리" button, if Show Dev Win Button is ticked.
    void CreateDevWinButton()
    {
        if (dialogueText == null)
            return;

        // Stacked under the quit button (corner buttons sit 30 px from the
        // corner), one under the other, skipping any that are switched off.
        float top = DevButtonsTop();

        if (showDevWinButton && GameSettings.DevWinButton)
        {
            devWinButton = UIBuilder.CreateCornerButton(CornerButtonsRoot(), "DevWinButton",
                "[개발] 즉시 승리", dialogueText.font, 24, new Vector2(240f, 60f),
                new Color(1f, 0.45f, 0.45f), Color.black, DevWin);
            ((RectTransform)devWinButton.transform).anchoredPosition = new Vector2(-30f, top);
            top -= 70f;
        }

        if (showDevSkipButton && GameSettings.DevSkipButton)
        {
            devSkipButton = UIBuilder.CreateCornerButton(CornerButtonsRoot(), "DevSkipButton",
                "[개발] 턴 넘기기", dialogueText.font, 24, new Vector2(240f, 60f),
                new Color(1f, 0.8f, 0.4f), Color.black, DevSkipRound);
            ((RectTransform)devSkipButton.transform).anchoredPosition = new Vector2(-30f, top);
            top -= 70f;
        }

        if (showDevRefillButton && GameSettings.DevRefillButton)
        {
            devRefillButton = UIBuilder.CreateCornerButton(CornerButtonsRoot(), "DevRefillButton",
                "[개발] 패 채우기", dialogueText.font, 24, new Vector2(240f, 60f),
                new Color(0.6f, 0.85f, 1f), Color.black, DevRefillHands);
            ((RectTransform)devRefillButton.transform).anchoredPosition = new Vector2(-30f, top);
        }
    }

    // Every party member gets all their spent cards back. A card already
    // chosen this round stays spent (or it could be played twice). Only while
    // the party is choosing, like the other dev buttons.
    void DevRefillHands()
    {
        if (state != BattleState.SELECTION || playingFreeCardNow || cardPickCallback != null)
            return;

        int returned = 0;
        for (int i = 0; i < playerParty.Count; i++)
        {
            Unit member = playerParty[i];
            if (member.IsDead())
                continue;

            // ChosenCard still holds LAST round's card until a new one is chosen,
            // so only count it if this member has chosen this round.
            Card chosen = chosenThisRound.Contains(i) ? member.ChosenCard : null;
            returned += member.ReturnSpentCards(c => chosen == null || c.frameIndex != chosen.frameIndex);
        }

        AddLog("(개발용 패 채우기: " + returned + "장이 돌아왔습니다)");

        // Show the current member's hand again, with the returned cards in it.
        if (selectionIndex < playerParty.Count)
        {
            handDisplay.Clear();
            ClearTargeting();
            PromptCardSelection(playerParty[selectionIndex]);
        }
    }

    // The party passes this round: everyone's card for this round is given
    // back (like Undo), then the round plays with only the enemies' cards.
    // Same rules as DevWin about when it works.
    void DevSkipRound()
    {
        if (state != BattleState.SELECTION || playingFreeCardNow || cardPickCallback != null)
            return;

        // Give back every card chosen this round, newest first (like Undo).
        for (int i = chosenThisRound.Count - 1; i >= 0; i--)
            playerParty[chosenThisRound[i]].UndoChoice();
        chosenThisRound.Clear();
        RefreshPartyPicks();

        // Tidy up the half-finished selection.
        pendingCard = null;
        handDisplay.Clear();
        ClearTargeting();
        for (int i = 0; i < playerHUDs.Count; i++)
            playerHUDs[i].SetActiveTurn(false);

        AddLog("(개발용 턴 넘기기: 파티는 이번 라운드에 아무것도 하지 않습니다)");
        devSkipRound = true;
        StartCoroutine(ResolveRound());
        RefreshUndoButton();
    }

    // Knocks out every enemy and wins. Only works while the party is choosing
    // cards (not mid-round, and not while a free card is playing), so the
    // round that is playing out can't get mixed up with it.
    void DevWin()
    {
        if (state != BattleState.SELECTION || playingFreeCardNow || cardPickCallback != null)
            return;

        // Tidy up the half-finished selection.
        pendingCard = null;
        handDisplay.Clear();
        ClearTargeting();

        foreach (Unit enemy in AliveEnemies())
        {
            enemy.currentHP = 0;
            RefreshHUD(enemy);

            // The normal fall animation, all enemies at once (StartCoroutine
            // doesn't wait, unlike "yield return").
            BattleHUD hud = GetHUDFor(enemy);
            if (battleAnimator != null)
                StartCoroutine(battleAnimator.PlayDeath(enemy, hud));
            else if (hud != null)
                hud.SetDefeated(true);
        }

        AddLog("(개발용 즉시 승리)");
        EndBattle(true);      // the normal win: rewards, HP saved, end screen
        RefreshUndoButton();  // grey out Undo now that the battle is over
    }

    // ---------- STEP 4: THE END ----------

    // Shows the win or lose message and stops the battle.
    void EndBattle(bool playerWon)
    {
        // DEV ONLY: the instant-win button is no use once the battle is over.
        if (devWinButton != null)
            devWinButton.gameObject.SetActive(false);
        if (devSkipButton != null)
            devSkipButton.gameObject.SetActive(false);
        if (devRefillButton != null)
            devRefillButton.gameObject.SetActive(false);

        // Revealed enemy cards and party picks don't matter any more either, nor the timing card.
        ClearRevealedCards();
        chosenThisRound.Clear();
        RefreshPartyPicks(); // (nobody has a pick now, so this just clears them)
        HideTiming();

        if (playerWon)
        {
            state = BattleState.WON;
            Announce("전투에서 승리했습니다!", "(모든 적을 물리쳤습니다 - 승리!)");

            // On the map: knocked-out members get back up with 1 HP, then the
            // artifacts' "battle won" moment runs (so a heal works on them too),
            // then the party's HP is remembered for the next battle.
            if (MapBattle)
            {
                foreach (Unit member in playerParty)
                {
                    if (member.IsDead())
                    {
                        member.currentHP = 1;
                        RefreshHUD(member);

                        // Get them back up on screen too (the panel loses its
                        // grey, the picture stands up again). StartCoroutine
                        // doesn't wait, so this plays while the win message shows.
                        BattleHUD hud = GetHUDFor(member);
                        if (battleAnimator != null)
                            StartCoroutine(battleAnimator.PlayRevive(member, hud));
                        else if (hud != null)
                            hud.SetDefeated(false);
                    }
                }

                foreach (Unit member in playerParty)
                {
                    foreach (Artifact artifact in ArtifactsFor(member))
                        artifact.OnBattleWon(member, this);
                }

                RunMemory.SavePartyHP(playerParty);

                // The save file: the boss beaten = the run is over (the save
                // is deleted); any other win = back to the map on 이어하기.
                if (RunMemory.BattleIsFinal)
                    RunMemory.EndRun();
                else
                    RunMemory.MarkBattleWon();
            }
        }
        else
        {
            state = BattleState.LOST;
            Announce("파티가 전멸했습니다.", "(파티가 전멸했습니다 - 패배)");

            // Defeat ends the run: the save file is deleted.
            if (MapBattle)
                RunMemory.EndRun();
        }

        // Show the end screen after a short pause (see ShowEndScreen below).
        StartCoroutine(ShowEndScreen(playerWon));
    }

    // Waits a moment so the player can see the last animation and message,
    // then (after a map win) offers a reward, then brings up the end screen.
    IEnumerator ShowEndScreen(bool playerWon)
    {
        yield return new WaitForSeconds(1.5f);

        // A won map battle (not the boss: the run ends there) may give an artifact.
        if (playerWon && MapBattle && !RunMemory.BattleIsFinal && rewardScreen != null)
        {
            List<ScriptableObject> offers = PickRewardOffers();

            if (offers.Count > 0)
            {
                bool done = false;

                rewardScreen.Show(offers, playerParty, (reward, memberIndex, frameIndex) =>
                {
                    // "as" is like a cast, but gives null instead of an error
                    // when the reward is the other kind.
                    Artifact artifact = reward as Artifact;
                    CardEffect effect = reward as CardEffect;

                    if (artifact != null)
                    {
                        RunMemory.GiveArtifact(memberIndex, artifact);
                        AddLog("(" + playerParty[memberIndex].unitName + "이(가) 유물 '" +
                            artifact.artifactName + "'을(를) 얻었습니다)");
                        ShowArtifactsOnHUDs(); // show the new icon
                    }
                    else if (effect != null)
                    {
                        Unit member = playerParty[memberIndex];

                        // Look at the frame BEFORE placing, to name the effect
                        // that is about to be destroyed (null = it was an attack).
                        List<Card> frames = member.BuildFrames();
                        CardEffect old = frameIndex < frames.Count ? frames[frameIndex].effect : null;

                        RunMemory.PlaceEffect(memberIndex, frameIndex, effect);
                        AddLog("(" + member.unitName + "이(가) 효과 '" +
                            effect.DisplayName + "'을(를) 얻었습니다)");

                        if (old != null)
                            AddLog("(기존 효과 '" + old.DisplayName + "'은(는) 사라졌습니다)");
                    }
                    done = true;
                });

                // Wait here until the player has chosen. "yield return null"
                // pauses this coroutine for one frame, so this checks once a frame.
                while (!done)
                    yield return null;
            }
        }

        if (endScreen != null)
        {
            // Is there another stage after this one? (Never true without stages.)
            bool hasNextStage = stages.Count > 0 && CurrentStageIndex() < stages.Count - 1;

            // Won the LAST stage = every stage is cleared.
            bool allCleared = playerWon && stages.Count > 0 && !hasNextStage;

            // A battle from the map: the map decides what comes next, and only
            // winning its last (boss) fight clears the run.
            if (MapBattle)
            {
                hasNextStage = false;
                allCleared = playerWon && RunMemory.BattleIsFinal;
            }

            endScreen.Show(playerWon, hasNextStage, allCleared);
        }
    }

    // ---------- REWARDS ----------

    // Up to 3 rewards from the current fight's Rewards (artifacts) and Effect
    // Rewards lists together, in random order, leaving out empty entries,
    // repeats, and artifacts the party already owns. (Effects may be won again:
    // each copy goes into its own frame.)
    // With a Reward Pool set, the pool picks instead (random, by rarity).
    List<ScriptableObject> PickRewardOffers()
    {
        if (rewardPool != null)
            return rewardPool.PickOffers();

        EnemySetup setup = CurrentSetup();

        if (setup == null)
            return new List<ScriptableObject>();

        // LINQ, one step per line:
        //   Where    keep only real ones the party doesn't own yet
        //   Distinct drop repeats (the same one listed twice)
        //   Cast     treat each as a plain ScriptableObject, so both lists fit together
        //   Concat   join the two lists into one
        //   OrderBy  sort by a random number = shuffle
        //   Take(3)  keep the first 3
        var artifacts = setup.rewards
            .Where(a => a != null && !RunMemory.Owns(a))
            .Distinct()
            .Cast<ScriptableObject>();

        var effects = setup.effectRewards
            .Where(e => e != null && !e.characterSpecific) // character cards are never rewards
            .Distinct()
            .Cast<ScriptableObject>();

        return artifacts
            .Concat(effects)
            .OrderBy(r => Random.value)
            .Take(3)
            .ToList();
    }

    // ---------- STAGES ----------

    // Which stage we are on, kept inside the Stages list. (Mathf.Clamp keeps a
    // number between a minimum and a maximum, in case the list got shorter.)
    int CurrentStageIndex()
    {
        return Mathf.Clamp(StageMemory.CurrentStage, 0, Mathf.Max(0, stages.Count - 1));
    }

    // The Enemy Setup for the current stage, or null if there are no stages
    // (or that entry in the list is empty).
    EnemySetup CurrentSetup()
    {
        // A fight picked on the map always wins over the Stages list.
        if (MapBattle)
            return RunMemory.BattleSetup;

        if (stages.Count == 0)
            return null;

        return stages[CurrentStageIndex()];
    }

    // Gives a freshly spawned enemy the deck and behavior its setup entry asks
    // for. Empty fields leave the prefab's own settings alone.
    void ApplySetupEntry(EnemySetupEntry entry, Unit unit)
    {
        if (entry.deckPreset != null)
        {
            unit.deckPreset = entry.deckPreset;

            // The hand was already built from the prefab's deck when the unit
            // spawned (in Unit.Awake), so build it again from the new deck.
            unit.ResetHand();
        }

        if (entry.enemyBehavior != null)
            unit.enemyBehavior = entry.enemyBehavior;
    }

    // DEV ONLY: applies a test enemy's optional changes to the spawned unit
    // (called before its HUD is filled in, so the HUD shows the new HP).
    void ApplyTestEnemy(TestEnemy test, Unit unit)
    {
        if (test.maxHP > 0)
        {
            unit.maxHP = test.maxHP;
            unit.currentHP = test.maxHP;
        }

        if (test.deck != null && test.deck.Count > 0)
            unit.SetDeckOverride(test.deck);

        if (test.behavior != null)
            unit.enemyBehavior = test.behavior;
    }
}