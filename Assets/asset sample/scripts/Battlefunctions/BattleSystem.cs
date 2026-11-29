using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// THE BIG PICTURE: how one battle works
//
//   1. SETUP      Spawn every unit into its slot and fill in the HUDs. Then put
//                 on the card effects the player chose on the Loadout scene.
//   2. SELECTION  Each party member, one after another, picks a card and
//                 then a target (click an enemy for an Attack, an ally for
//                 a Heal). Nothing happens yet.
//   3. RESOLVE    Every unit's card is collected (the enemies pick random
//                 cards). Attacks are played out from the lowest card
//                 number to the highest.
//   4. Go back to step 2, until one whole side is defeated. Then the end
//                 screen appears, where the player can retry.
//
// RULES BUILT IN
//   - Lower card number = faster = attacks first.
//   - A card is a FRAME: its number is both its speed and its strength. An
//     empty frame (Attack) deals damage equal to its number. A Heal frame
//     restores that much HP instead. A Shield frame gives that much shield,
//     which soaks up damage first and disappears at the end of the round.
//   - If two or more units play the SAME number, all of those cards are
//     cancelled ("whiffed"), attacks AND heals, even on the same team.
//   - If a unit is knocked out before its turn, its card never takes effect.
//     A heal aimed at a unit that is already knocked out fizzles.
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

    // Optional: the party shared with the Loadout scene (see PartyData). If you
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

    // During SELECTION, which party member is choosing (0 = first member).
    private int selectionIndex = 0;

    // The card the current party member has clicked but not locked in yet.
    // It only becomes their real choice once they click a target.
    private Card pendingCard;

    // True while a FREE special card is being played (see PlaySpecialNow).
    // Undo and normal card picking wait until it is done.
    private bool playingSpecialNow;

    // The party member who taunted this round (see the Taunt special card), or
    // null. Enemies must aim their cards at them. Cleared at the end of every round.
    private Unit tauntingUnit;

    // While PickCard is waiting, a click on a card in the hand is sent here
    // instead of starting a normal pick. null the rest of the time.
    private System.Action<Card> cardPickCallback;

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
        public Card card;       // the card itself (its number and effect)
        public int cardValue;   // the card's number (= how fast it is)
        public bool whiffed;    // true if cancelled by a same-number clash
    }

    // ---------- SMALL HELPERS ----------

    // Adds a line to the battle log and refreshes the log text on screen.
    void AddLog(string message)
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

    // Writes one line to the battle log.
    public void AddLogLine(string message)
    {
        AddLog(message);
    }

    // Updates a unit's HP and shield on its HUD (after an artifact changed them).
    public void RefreshHUD(Unit unit)
    {
        BattleHUD hud = GetHUDFor(unit);
        if (hud != null)
        {
            hud.SetHP(unit.currentHP);
            hud.SetShield(unit.Shield);
        }
    }

    // Shows each party member's artifact icons right after their name on their
    // HUD panel (see BattleHUD.SetArtifacts).
    void ShowArtifactsOnHUDs()
    {
        for (int i = 0; i < playerParty.Count; i++)
            playerHUDs[i].SetArtifacts(ArtifactsFor(playerParty[i]));
    }

    // The artifacts a unit holds. Only party members in a map battle have any
    // (they come from RunMemory, by party position); everyone else gets an
    // empty list.
    List<Artifact> ArtifactsFor(Unit unit)
    {
        int index = playerParty.IndexOf(unit);

        if (!RunMemory.InMapBattle || index < 0)
            return new List<Artifact>();

        return RunMemory.ArtifactsOf(index);
    }

    // True if one of the unit's artifacts lets its card ignore a clash with
    // "other"'s card.
    bool IgnoresClash(Unit unit, Unit other)
    {
        // They are enemies if exactly one of them is in the party.
        bool otherIsEnemy = playerParty.Contains(unit) != playerParty.Contains(other);

        foreach (Artifact artifact in ArtifactsFor(unit))
        {
            if (artifact.IgnoresClash(unit, other, otherIsEnemy))
                return true;
        }
        return false;
    }

    // How strong a played card is: its printed number, changed by every
    // artifact the party holds (an artifact can affect enemy cards too, so ALL
    // holders are asked, not just the card's owner). Never below 0.
    // Speed and clashes keep using the printed number (cardValue).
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
        // Use the shared party if there is one, otherwise the list on this object.
        List<GameObject> partyPrefabs = (partyData != null) ? partyData.memberPrefabs : playerPrefabs;

        SpawnSide(partyPrefabs, playerSlots, playerParty, playerHUDs, "Player");

        // Enemies: from the current stage's Enemy Setup if there are stages,
        // otherwise from the Enemy Prefabs list.
        EnemySetup setup = CurrentSetup();

        if (setup != null)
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

        // Put on the card effects the player chose on the Loadout scene (they are
        // kept between scenes, and through a Retry). If nothing was chosen, every
        // unit simply keeps the effects from its Deck Preset.
        LoadoutMemory.ApplyTo(playerParty);

        // On the map, artifacts and HP carry over.
        if (RunMemory.InMapBattle)
        {
            // Special cards won earlier in the run replace their frames.
            RunMemory.ApplySpecialCards(playerParty);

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

        // Collect every enemy's name into a list of strings.
        // ".Select(...)" is LINQ: it picks one value out of each item.
        List<string> enemyNames = enemyParty.Select(u => u.unitName).ToList();

        // Different message for one enemy versus several.
        string introText = enemyNames.Count == 1
            ? "야생의 " + enemyNames[0] + "이(가) 나타났다..."
            : "적들이 나타났다: " + string.Join(", ", enemyNames) + "!";

        // With stages, say which stage this is first, like "스테이지 2 / 3: 숲의 입구".
        // From the map: just the fight's name. From the Stages list: its number too.
        if (RunMemory.InMapBattle)
            AddLog("(" + setup.setupName + ")");
        else if (setup != null)
            AddLog("(스테이지 " + (CurrentStageIndex() + 1) + " / " + stages.Count + ": " + setup.setupName + ")");

        dialogueText.text = introText;
        AddLog(introText);

        // Pause this function for 2 seconds so the player can read the message.
        yield return new WaitForSeconds(2f);

        BeginSelectionPhase();
    }

    // ---------- STEP 2: SELECTION ----------

    // Starts a new round of choosing, beginning with the first party member.
    void BeginSelectionPhase()
    {
        state = BattleState.SELECTION;
        selectionIndex = 0;
        chosenThisRound.Clear(); // a new round: nothing to undo yet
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
                && !playingSpecialNow);
    }

    // Runs when the Undo button is clicked: the most recent party member gets
    // their card back and it becomes their turn again.
    void OnUndoClicked()
    {
        if (state != BattleState.SELECTION || chosenThisRound.Count == 0 || playingSpecialNow)
            return;

        // Take the last entry off the end of the list.
        int lastIndex = chosenThisRound[chosenThisRound.Count - 1];
        chosenThisRound.RemoveAt(chosenThisRound.Count - 1);

        playerParty[lastIndex].UndoChoice();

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
        // A special card is asking the player to pick a card (see PickCard).
        // This comes first, because a turn-using special card asks while the
        // round is already playing out (not in SELECTION).
        if (cardPickCallback != null)
        {
            cardPickCallback(card);
            return;
        }

        if (state != BattleState.SELECTION)
            return;

        if (playingSpecialNow)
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
        if (state != BattleState.SELECTION || playingSpecialNow)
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
    // to target. An Attack can hit any living enemy. A Heal can go to any living
    // ally, including the user.
    void ShowTargetsFor(Unit member, Card card)
    {
        // Start from a clean slate, in case a different card was picked before.
        ClearTargeting();

        // A special card has no target: the player confirms it by clicking (or
        // dragging onto) their OWN panel, so only that panel lights up.
        if (card.IsSpecial)
        {
            dialogueText.text = member.unitName + ", " + card.special.DisplayName
                + " 사용: 자신을 선택하세요";

            int index = playerParty.IndexOf(member);
            playerHUDs[index].SetTargetable(true, () => OnTargetChosen(member, member));
            return;
        }

        // Heal and Shield go to allies; Attack goes to enemies.
        if (card.TargetsAllies)
        {
            if (card.effect == CardEffect.Shield)
                dialogueText.text = member.unitName + ", 방어막을 씌울 대상을 선택하세요:";
            else if (card.effect == CardEffect.DamageUp)
                dialogueText.text = member.unitName + ", 강화할 대상을 선택하세요:";
            else
                dialogueText.text = member.unitName + ", 치료할 대상을 선택하세요:";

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
            dialogueText.text = (card.effect == CardEffect.DamageDown)
                ? member.unitName + ", 약화시킬 대상을 선택하세요:"
                : member.unitName + ", 공격할 대상을 선택하세요:";

            for (int i = 0; i < enemyParty.Count; i++)
            {
                Unit enemy = enemyParty[i];

                // Only living enemies can be attacked.
                if (!enemy.IsDead())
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
        if (state != BattleState.SELECTION || pendingCard == null || playingSpecialNow)
            return;

        // A FREE special card happens right away, and the member keeps their turn.
        if (pendingCard.IsSpecial && !pendingCard.special.usesTurn)
        {
            StartCoroutine(PlaySpecialNow(member, pendingCard));
            return;
        }

        // Spend the card. If it isn't in the hand, ignore the click.
        if (!member.ChooseCard(pendingCard))
            return;

        member.ChosenTarget = target;
        pendingCard = null;
        chosenThisRound.Add(selectionIndex); // remember it, so it can be undone

        handDisplay.Clear(); // remove the card buttons
        ClearTargeting();    // turn the target highlights off

        // Move on to the next party member.
        selectionIndex++;
        PromptNextPartyMemberSelection();
    }

    // Plays a FREE special card (one with Uses Turn off) during selection:
    // spend it, let it do its thing, then show the member's hand again so they
    // can still pick their card for the round.
    IEnumerator PlaySpecialNow(Unit member, Card card)
    {
        pendingCard = null;

        if (!member.SpendCard(card))
            yield break;

        playingSpecialNow = true;
        handDisplay.Clear();
        ClearTargeting();
        RefreshUndoButton();

        AddLog(member.unitName + "이(가) " + card.special.DisplayName + " 사용!");
        yield return card.special.Play(member, card, this);

        playingSpecialNow = false;
        PromptCardSelection(member); // the hand again, with any returned cards
        RefreshUndoButton();
    }

    // For special cards: the living members of "unit"'s own team (unit included).
    public List<Unit> LivingAlliesOf(Unit unit)
    {
        return playerParty.Contains(unit) ? AlivePartyMembers() : AliveEnemies();
    }

    // For the Taunt special card: for the rest of this round, every enemy card
    // aimed at the party goes to "unit".
    public void SetTaunt(Unit unit)
    {
        tauntingUnit = unit;
    }

    // For special cards: shows "choices" in the hand and waits until the player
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

    // How an enemy picks its target. The CARD decides who is allowed: an Attack
    // goes to a living party member, a Heal or Shield goes to a living enemy
    // (its own side). If the enemy has an Enemy Behavior assigned, that behavior picks
    // among them (for example the Bully picks the one with the lowest HP).
    // With no behavior, it picks randomly.
    // TAUNT: if a living party member taunted this round, every enemy card aimed
    // at the party must go to them.
    Unit ChooseTargetFor(Unit enemy, Card card)
    {
        if (!card.TargetsAllies && tauntingUnit != null && !tauntingUnit.IsDead())
            return tauntingUnit;

        List<Unit> candidates = card.TargetsAllies
            ? AliveEnemies()
            : AlivePartyMembers();

        if (enemy.enemyBehavior != null)
            return enemy.enemyBehavior.ChooseTarget(enemy, candidates);

        return candidates[Random.Range(0, candidates.Count)];
    }

    // How an enemy picks which card to play, and then plays it.
    // partyCards is the list of card NUMBERS the party chose this round. The
    // behavior only gets to use it if its "Can See Party Cards" switch is on.
    Card ChooseCardFor(Unit enemy, List<int> partyCards)
    {
        if (enemy.enemyBehavior != null)
        {
            Card card = enemy.enemyBehavior.ChooseCard(enemy, partyCards);

            // ChooseCard spends the card from the hand. It returns false if the
            // card wasn't in the hand, and then we fall back to a random one below.
            if (enemy.ChooseCard(card))
                return card;
        }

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

        // Special cards played this round. They are kept OUT of "actions", so
        // they never clash and are not sorted by number.
        List<BattleAction> specialActions = new List<BattleAction>();

        // A) Each living party member plays the card they picked on the target they clicked.
        foreach (Unit member in playerParty)
        {
            if (member.IsDead())
                continue;

            if (member.ChosenCard.IsSpecial)
            {
                specialActions.Add(new BattleAction { actor = member, card = member.ChosenCard });
                continue;
            }

            actions.Add(new BattleAction
            {
                actor = member,
                target = member.ChosenTarget,
                card = member.ChosenCard,
                cardValue = member.ChosenCard.number
            });
        }

        // SPECIAL CARDS (the turn-using ones) happen first, the moment the round
        // starts, in party order. This is BEFORE the enemies choose, so cards
        // like Taunt can change what the enemies do.
        foreach (BattleAction special in specialActions)
        {
            AddLog(special.actor.unitName + "이(가) " + special.card.special.DisplayName + " 사용!");
            yield return special.card.special.Play(special.actor, special.card, this);
            yield return new WaitForSeconds(0.5f);
        }

        // The NUMBERS of the cards the party chose this round. Enemies are only
        // allowed to look at this if their behavior has "Can See Party Cards" on.
        List<int> partyCards = playerParty
            .Where(u => !u.IsDead() && u.ChosenCard != null && !u.ChosenCard.IsSpecial)
            .Select(u => u.ChosenCard.number)
            .ToList();

        // B) Each living enemy picks its card first, then a target that fits it
        // (an enemy Attack goes at the party, an enemy Heal goes to its own side).
        // It uses its personality (Enemy Behavior) if it has one, or random if not.
        foreach (Unit enemy in enemyParty)
        {
            if (enemy.IsDead())
                continue;

            Card card = ChooseCardFor(enemy, partyCards);
            Unit target = ChooseTargetFor(enemy, card);

            actions.Add(new BattleAction
            {
                actor = enemy,
                target = target,
                card = card,
                cardValue = card.number
            });
        }

        // C) WHIFF RULE: group the attacks by card number. Any group with 2
        // or more attacks means a clash, so the attacks in that group are
        // cancelled, no matter which team they're on. The one exception: an
        // artifact can let its holder's card ignore some of the other cards
        // (see Artifact.IgnoresClash). A card is cancelled if ANY other card in
        // its group is not ignored.
        var groupedByValue = actions.GroupBy(a => a.cardValue);
        foreach (var group in groupedByValue)
        {
            if (group.Count() >= 2)
            {
                foreach (var action in group)
                {
                    // ".Any(...)" is LINQ: true if at least one item matches.
                    action.whiffed = group.Any(other =>
                        other != action && !IgnoresClash(action.actor, other.actor));
                }
            }
        }

        // D) SORT by card number, lowest first. Lower number = faster.
        List<BattleAction> orderedActions = actions.OrderBy(a => a.cardValue).ToList();

        // Remembers which clashes we've already announced, so each clash is
        // written to the log only once (not once per attacker).
        HashSet<BattleAction> loggedWhiffGroups = new HashSet<BattleAction>();

        // E) PLAY OUT the attacks one at a time, fastest first.
        foreach (BattleAction action in orderedActions)
        {
            // The attacker was knocked out earlier this round, so it never
            // gets to attack. (This is the "faster attack kills the slower
            // one" rule.)
            if (action.actor.IsDead())
                continue;

            // The target was already defeated earlier this round, so there's
            // nothing left to hit.
            if (action.target.IsDead())
            {
                if (action.card.effect == CardEffect.Heal)
                {
                    dialogueText.text = action.actor.unitName + "의 치료 대상이 이미 쓰러졌습니다!";
                    AddLog("(" + action.actor.unitName + "의 치료가 실패했습니다 - 대상이 이미 쓰러짐)");
                }
                else if (action.card.effect == CardEffect.Shield)
                {
                    dialogueText.text = action.actor.unitName + "의 방어막 대상이 이미 쓰러졌습니다!";
                    AddLog("(" + action.actor.unitName + "의 방어막이 실패했습니다 - 대상이 이미 쓰러짐)");
                }
                else if (action.card.effect == CardEffect.DamageUp || action.card.effect == CardEffect.DamageDown)
                {
                    string effectName = CardEffectInfo.DisplayName(action.card.effect);
                    dialogueText.text = action.actor.unitName + "의 " + effectName + " 대상이 이미 쓰러졌습니다!";
                    AddLog("(" + action.actor.unitName + "의 " + effectName + "이(가) 실패했습니다 - 대상이 이미 쓰러짐)");
                }
                else
                {
                    dialogueText.text = action.actor.unitName + "의 공격이 대상을 찾지 못했습니다!";
                    AddLog("(" + action.actor.unitName + "의 공격이 빗나갔습니다 - 대상이 이미 쓰러짐)");
                }
                yield return new WaitForSeconds(1f);
                continue; // skip to the next attack
            }

            // This attack was cancelled by a same-number clash.
            if (action.whiffed)
            {
                // Announce each clash only once.
                if (!loggedWhiffGroups.Contains(action))
                {
                    // Find everyone who clashed on this same number.
                    var collidingGroup = orderedActions.Where(a => a.cardValue == action.cardValue && a.whiffed);
                    string names = string.Join(", ", collidingGroup.Select(a => a.actor.unitName));
                    dialogueText.text = "카드가 서로 충돌하여 무효화되었습니다!";

                    if (collidingGroup.Count() >= 2)
                        AddLog("(" + names + "이(가) 모두 " + action.cardValue + "번을 선택하여 카드가 취소되었습니다)");
                    else
                        AddLog("(" + names + "의 " + action.cardValue + "번 카드가 충돌로 취소되었습니다)");

                    // Cards with this number that an artifact saved from the clash.
                    var savedByArtifact = orderedActions.Where(a => a.cardValue == action.cardValue && !a.whiffed);
                    if (savedByArtifact.Any())
                    {
                        string savedNames = string.Join(", ", savedByArtifact.Select(a => a.actor.unitName));
                        AddLog("(" + savedNames + "의 카드는 유물 덕분에 취소되지 않았습니다)");
                    }

                    // Mark all of them as already announced.
                    foreach (var a in collidingGroup)
                        loggedWhiffGroups.Add(a);

                    // Animate the clash: every unit involved shakes and flashes.
                    if (battleAnimator != null)
                    {
                        List<Unit> clashingUnits = collidingGroup
                            .Where(x => !x.actor.IsDead())
                            .Select(x => x.actor)
                            .ToList();

                        yield return battleAnimator.PlayClash(clashingUnits);
                    }

                    yield return new WaitForSeconds(1.5f);
                }
                continue; // no damage for a cancelled attack
            }

            // The card's strength: its number, changed by any artifacts.
            int strength = CardStrength(action.actor, action.card);
            if (strength != action.card.number)
                AddLog("(유물 효과: " + action.actor.unitName + "의 " + action.card.number
                    + "번 카드 세기 " + action.card.number + " → " + strength + ")");

            // Carry out the card: a Heal restores HP, a Shield gives a shield, and
            // an Attack deals damage. The strength decides how much in each case.
            // "yield return" on another coroutine waits until that one is done.
            if (action.card.effect == CardEffect.Heal)
                yield return ApplyHeal(action.actor, action.target, strength);
            else if (action.card.effect == CardEffect.Shield)
                yield return ApplyShield(action.actor, action.target, strength);
            else if (action.card.effect == CardEffect.DamageUp || action.card.effect == CardEffect.DamageDown)
                yield return ApplyDamageEffect(action.actor, action.target, action.card.effect, strength);
            else
                yield return ApplyAttack(action.actor, action.target, strength);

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

        // Everyone has acted and nobody has won yet. Shields only last one round,
        // so remove them all before the next round starts.
        ClearAllShields();

        // A taunt only lasts one round too.
        tauntingUnit = null;

        // Damage Up / Down count down by one round.
        TickDamageEffects();

        // Start the next round.
        BeginSelectionPhase();
    }

    // Deals one attack: shows the message, plays the animation, subtracts HP at
    // the moment of impact, and updates the HP bar.
    IEnumerator ApplyAttack(Unit attacker, Unit defender, int cardValue)
    {
        // The card number, changed by the attacker's Damage Up / Down (if any).
        int damage = ModifiedDamage(attacker, cardValue);

        // A short note for the log when the damage was changed, like " [강화]".
        string effectNote = DamageEffectNote(attacker);

        // The defender's shield soaks up damage first. Work out how much it will
        // block and how much gets through.
        int blocked = Mathf.Min(defender.Shield, damage);
        int dealt = damage - blocked;
        bool fullyBlocked = (dealt == 0);

        if (fullyBlocked)
        {
            dialogueText.text = defender.unitName + "의 방어막이 " + attacker.unitName + "의 공격을 모두 막았습니다!";
            AddLog("(" + defender.unitName + "의 방어막이 " + attacker.unitName +
                "의 공격(" + damage + ")을 모두 막았습니다" + effectNote + ")");
        }
        else
        {
            // If the shield blocked part of it, say how much.
            string blockedNote = (blocked > 0) ? " (방어막이 " + blocked + " 막음)" : "";

            dialogueText.text = attacker.unitName + "이(가) " + defender.unitName + "에게 " + dealt + "의 피해를 입혔습니다!" + blockedNote;
            AddLog("(" + attacker.unitName + "이(가) " + defender.unitName +
                "에게 " + dealt + "의 피해를 입혔습니다" + blockedNote + effectNote + ")");
        }

        // The damage itself, packaged as a small function so the animation can
        // trigger it at the exact moment the hit lands.
        System.Action applyDamage = () =>
        {
            // The damage (the card number, after Damage Up / Down). A shield soaks
            // up part or all of it (that happens inside Unit.TakeDamage).
            defender.TakeDamage(damage);

            // Update the defender's HP bar and shield.
            BattleHUD defenderHUD = GetHUDFor(defender);
            if (defenderHUD != null)
            {
                defenderHUD.SetHP(defender.currentHP);
                defenderHUD.SetShield(defender.Shield);
            }
        };

        if (battleAnimator != null)
        {
            // Lunge, hit, react. applyDamage runs at the moment of impact.
            yield return battleAnimator.PlayAttack(attacker, defender,
                GetHUDFor(attacker), GetHUDFor(defender), applyDamage, fullyBlocked);
        }
        else
        {
            // No animator assigned: just apply the damage right away.
            applyDamage();
        }

        // If that hit knocked the defender out, it falls: it tips over, sinks and
        // fades away, and its info panel goes grey.
        if (defender.IsDead())
        {
            // Tell the player who fell, both in the main message box and the log.
            dialogueText.text = defender.unitName + "이(가) 쓰러졌습니다!";
            AddLog("(" + defender.unitName + "이(가) 쓰러졌습니다)");

            BattleHUD defeatedHUD = GetHUDFor(defender);

            if (battleAnimator != null)
                yield return battleAnimator.PlayDeath(defender, defeatedHUD);
            else if (defeatedHUD != null)
                defeatedHUD.SetDefeated(true); // no animator: at least grey the panel
        }

        // Pause so the player can read the message. (Shorter when an animation
        // already took up some of the time.)
        yield return new WaitForSeconds(battleAnimator != null ? 1f : 1.5f);
    }

    // Plays one Heal card: shows the message, plays the animation, restores HP at
    // the moment of impact, and updates the HP bar.
    public IEnumerator ApplyHeal(Unit healer, Unit target, int amount)
    {
        dialogueText.text = healer.unitName + "이(가) " + target.unitName + "을(를) " + amount + "만큼 치료했습니다!";
        AddLog("(" + healer.unitName + "이(가) " + target.unitName +
            "을(를) " + amount + "만큼 치료했습니다)");

        // The heal itself, packaged as a small function so the animation can
        // trigger it at the exact moment the heal lands.
        System.Action applyHeal = () =>
        {
            // Unit.Heal never goes above max HP.
            target.Heal(amount);

            BattleHUD targetHUD = GetHUDFor(target);
            if (targetHUD != null)
                targetHUD.SetHP(target.currentHP);
        };

        if (battleAnimator != null)
        {
            yield return battleAnimator.PlayHeal(target, GetHUDFor(healer),
                GetHUDFor(target), applyHeal);
        }
        else
        {
            // No animator assigned: just apply the heal right away.
            applyHeal();
        }

        // Pause so the player can read the message.
        yield return new WaitForSeconds(battleAnimator != null ? 1f : 1.5f);
    }

    // Plays one Shield card: shows the message, plays the animation, and puts
    // the shield on the target at the moment of impact.
    public IEnumerator ApplyShield(Unit giver, Unit target, int amount)
    {
        dialogueText.text = giver.unitName + "이(가) " + target.unitName + "에게 " + amount + "의 방어막을 씌웠습니다!";
        AddLog("(" + giver.unitName + "이(가) " + target.unitName +
            "에게 " + amount + "의 방어막을 씌웠습니다)");

        // The shield itself, packaged as a small function so the animation can
        // trigger it at the exact moment the shield lands.
        System.Action applyShield = () =>
        {
            // Shields stack: this adds to any shield the target already has.
            target.AddShield(amount);

            BattleHUD targetHUD = GetHUDFor(target);
            if (targetHUD != null)
                targetHUD.SetShield(target.Shield);
        };

        if (battleAnimator != null)
        {
            yield return battleAnimator.PlayShield(target, GetHUDFor(giver),
                GetHUDFor(target), applyShield);
        }
        else
        {
            // No animator assigned: just apply the shield right away.
            applyShield();
        }

        // Pause so the player can read the message.
        yield return new WaitForSeconds(battleAnimator != null ? 1f : 1.5f);
    }

    // Plays one Damage Up or Damage Down card: shows the message, plays the
    // animation, and starts the effect on the target. The card's number is how
    // many rounds it lasts (this round included).
    IEnumerator ApplyDamageEffect(Unit giver, Unit target, CardEffect effect, int rounds)
    {
        bool isUp = (effect == CardEffect.DamageUp);

        // Shown as a percentage: 1.5 becomes "150%". Mathf.RoundToInt turns a
        // decimal number into a whole number.
        int percent = Mathf.RoundToInt((isUp ? damageUpMultiplier : damageDownMultiplier) * 100f);
        string message = giver.unitName + "이(가) " + target.unitName + "의 공격력을 " + rounds +
            "라운드 동안 " + percent + "%로 " + (isUp ? "높였습니다" : "낮췄습니다");

        dialogueText.text = message + "!";
        AddLog("(" + message + ")");

        // The effect itself, packaged as a small function so the animation can
        // trigger it at the exact moment it lands.
        System.Action applyEffect = () =>
        {
            if (isUp)
                target.AddDamageUp(rounds);
            else
                target.AddDamageDown(rounds);

            RefreshDamageEffectHUD(target);
        };

        if (battleAnimator != null)
        {
            yield return battleAnimator.PlayDamageEffect(target, GetHUDFor(giver),
                GetHUDFor(target), isUp, applyEffect);
        }
        else
        {
            // No animator assigned: just apply the effect right away.
            applyEffect();
        }

        // Pause so the player can read the message.
        yield return new WaitForSeconds(battleAnimator != null ? 1f : 1.5f);
    }

    // The damage an attack really deals: the card number times the attacker's
    // Damage Up and/or Damage Down. Halves round UP (1.5 becomes 2, 4.5 becomes 5).
    // ("+ 0.5f" then rounding down is a simple way to round half up. Unity's
    // Mathf.RoundToInt rounds 2.5 to 2, which would feel random to the player.)
    int ModifiedDamage(Unit attacker, int baseDamage)
    {
        float damage = baseDamage;

        if (attacker.DamageUpRounds > 0)
            damage *= damageUpMultiplier;

        if (attacker.DamageDownRounds > 0)
            damage *= damageDownMultiplier;

        return Mathf.FloorToInt(damage + 0.5f);
    }

    // A note for the battle log saying which effects changed an attack.
    string DamageEffectNote(Unit attacker)
    {
        bool up = attacker.DamageUpRounds > 0;
        bool down = attacker.DamageDownRounds > 0;

        if (up && down) return " [강화, 약화]";
        if (up) return " [강화]";
        if (down) return " [약화]";
        return "";
    }

    // Counts one round off every unit's Damage Up / Down and updates the HUDs.
    // Runs at the end of each round.
    void TickDamageEffects()
    {
        List<Unit> everyone = new List<Unit>(playerParty);
        everyone.AddRange(enemyParty);

        foreach (Unit unit in everyone)
        {
            unit.TickDamageEffects();
            RefreshDamageEffectHUD(unit);
        }
    }

    // Shows a unit's current Damage Up / Down rounds on its panel.
    void RefreshDamageEffectHUD(Unit unit)
    {
        BattleHUD hud = GetHUDFor(unit);
        if (hud != null)
            hud.SetDamageEffects(unit.DamageUpRounds, unit.DamageDownRounds);
    }

    // Removes every shield on both sides and refreshes the HUDs. Shields only
    // last one round, so this runs at the end of each round.
    void ClearAllShields()
    {
        List<Unit> everyone = new List<Unit>(playerParty);
        everyone.AddRange(enemyParty);

        foreach (Unit unit in everyone)
        {
            unit.ClearShield();

            BattleHUD hud = GetHUDFor(unit);
            if (hud != null)
                hud.SetShield(0);
        }
    }

    // ---------- STEP 4: THE END ----------

    // Shows the win or lose message and stops the battle.
    void EndBattle(bool playerWon)
    {
        if (playerWon)
        {
            state = BattleState.WON;
            dialogueText.text = "전투에서 승리했습니다!";
            AddLog("(모든 적을 물리쳤습니다 - 승리!)");

            // On the map: knocked-out members get back up with 1 HP, then the
            // artifacts' "battle won" moment runs (so a heal works on them too),
            // then the party's HP is remembered for the next battle.
            if (RunMemory.InMapBattle)
            {
                foreach (Unit member in playerParty)
                {
                    if (member.IsDead())
                    {
                        member.currentHP = 1;
                        RefreshHUD(member);
                    }
                }

                foreach (Unit member in playerParty)
                {
                    foreach (Artifact artifact in ArtifactsFor(member))
                        artifact.OnBattleWon(member, this);
                }

                RunMemory.SavePartyHP(playerParty);
            }
        }
        else
        {
            state = BattleState.LOST;
            dialogueText.text = "파티가 전멸했습니다.";
            AddLog("(파티가 전멸했습니다 - 패배)");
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
        if (playerWon && RunMemory.InMapBattle && !RunMemory.BattleIsFinal && rewardScreen != null)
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
                    SpecialCard special = reward as SpecialCard;

                    if (artifact != null)
                    {
                        RunMemory.GiveArtifact(memberIndex, artifact);
                        AddLog("(" + playerParty[memberIndex].unitName + "이(가) 유물 '" +
                            artifact.artifactName + "'을(를) 얻었습니다)");
                        ShowArtifactsOnHUDs(); // show the new icon
                    }
                    else if (special != null)
                    {
                        RunMemory.GiveSpecialCard(memberIndex, frameIndex, special);
                        AddLog("(" + playerParty[memberIndex].unitName + "이(가) 특수 카드 '" +
                            special.DisplayName + "'을(를) 얻었습니다)");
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
            if (RunMemory.InMapBattle)
            {
                hasNextStage = false;
                allCleared = playerWon && RunMemory.BattleIsFinal;
            }

            endScreen.Show(playerWon, hasNextStage, allCleared);
        }
    }

    // ---------- REWARDS ----------

    // Up to 3 rewards from the current fight's Rewards (artifacts) and Special
    // Card Rewards lists together, in random order, leaving out empty entries,
    // repeats, and anything the party already owns.
    List<ScriptableObject> PickRewardOffers()
    {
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

        var specials = setup.specialCardRewards
            .Where(s => s != null && !RunMemory.OwnsSpecialCard(s))
            .Distinct()
            .Cast<ScriptableObject>();

        return artifacts
            .Concat(specials)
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
        if (RunMemory.InMapBattle)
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
}