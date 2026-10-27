using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// THE BIG PICTURE: how one battle works
//
//   1. SETUP      Spawn every unit into its slot and fill in the HUDs.
//   2. SELECTION  Each party member, one after another, picks a target
//                 (click an enemy) and then a card. Nothing attacks yet.
//   3. RESOLVE    Every unit's card is collected (the enemies pick random
//                 cards). Attacks are played out from the lowest card
//                 number to the highest.
//   4. Go back to step 2, until one whole side is defeated. Then the end
//                 screen appears, where the player can retry.
//
// RULES BUILT IN
//   - Lower card number = faster = attacks first.
//   - Damage = the card number.
//   - If two or more units play the SAME number, all of those attacks
//     are cancelled ("whiffed"), even if they are on the same team.
//   - If a unit is knocked out before its turn, its attack never happens.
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

    // ---------- SHARED UI ----------
    [Header("Shared UI")]
    public HandDisplay handDisplay; // shows the card buttons
    public Text dialogueText;       // the main message box

    // Optional: plays the attack and clash animations. Leave empty for no animations.
    public BattleAnimator battleAnimator;

    // Optional: the panel shown when the battle ends, with a Retry button.
    // Leave empty to skip it.
    public EndScreen endScreen;

    // Optional running history of what happened. Leave empty to skip logging.
    public Text battleLogText;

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

    // ONE planned attack this round. We build a list of these, sort it, and
    // then play them out one by one.
    // (A "private class" inside a class is a helper only this script uses.)
    private class BattleAction
    {
        public Unit actor;      // who is attacking
        public Unit target;     // who is being attacked
        public int cardValue;   // the card they played (= speed AND damage)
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
    void SpawnSide(List<GameObject> prefabs, List<BattleSlot> slots,
        List<Unit> party, List<BattleHUD> huds, string sideName)
    {
        party.Clear();
        huds.Clear();

        int slotIndex = 0; // which slot we are about to fill

        foreach (GameObject prefab in prefabs)
        {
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
        SpawnSide(playerPrefabs, playerSlots, playerParty, playerHUDs, "Player");
        SpawnSide(enemyPrefabs, enemySlots, enemyParty, enemyHUDs, "Enemy");

        // A battle needs at least one fighter on each side.
        if (playerParty.Count == 0 || enemyParty.Count == 0)
        {
            Debug.LogError("BattleSystem: need at least one player and one enemy to start.");
            yield break; // stop this coroutine
        }

        // Collect every enemy's name into a list of strings.
        // ".Select(...)" is LINQ: it picks one value out of each item.
        List<string> enemyNames = enemyParty.Select(u => u.unitName).ToList();

        // Different message for one enemy versus several.
        string introText = enemyNames.Count == 1
            ? "야생의 " + enemyNames[0] + "이(가) 나타났다..."
            : "적들이 나타났다: " + string.Join(", ", enemyNames) + "!";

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
        PromptNextPartyMemberSelection();
    }

    // Moves on to the next party member who needs to choose. When everyone
    // has chosen, it starts the resolve step. Each member does two things:
    // pick a target, then pick a card. Nobody attacks yet.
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
            return;
        }

        Unit currentMember = playerParty[selectionIndex];
        playerHUDs[selectionIndex].SetActiveTurn(true);

        PromptTargetSelection(currentMember);
    }

    // Part 1 of a member's turn: make the living enemies clickable.
    void PromptTargetSelection(Unit member)
    {
        dialogueText.text = member.unitName + ", 대상을 선택하세요:";

        for (int i = 0; i < enemyParty.Count; i++)
        {
            Unit enemy = enemyParty[i];

            // Only living enemies can be targeted.
            if (!enemy.IsDead())
                // "() => ..." = a tiny function that runs LATER, when this
                // enemy's panel is clicked.
                enemyHUDs[i].SetTargetable(true, () => OnEnemyTargetChosen(member, enemy));
            else
                enemyHUDs[i].SetTargetable(false, null);
        }
    }

    // Runs when the player clicks an enemy's panel.
    void OnEnemyTargetChosen(Unit member, Unit target)
    {
        // Ignore clicks if we're not in the selection stage.
        if (state != BattleState.SELECTION)
            return;

        member.ChosenTarget = target;

        // Turn targeting off on every enemy now that a choice was made.
        foreach (BattleHUD hud in enemyHUDs)
            hud.SetTargetable(false, null);

        PromptCardSelection(member);
    }

    // Part 2 of a member's turn: show their cards as buttons.
    void PromptCardSelection(Unit member)
    {
        dialogueText.text = member.unitName + "이(가) " + member.ChosenTarget.unitName +
            "을(를) 공격합니다 - 공격을 선택하세요:";

        // When a card button is clicked, OnCardChosen runs with that card's number.
        handDisplay.Show(member.GetHand(), (cardNumber) => OnCardChosen(member, cardNumber));
    }

    // Runs when the player clicks a card button.
    void OnCardChosen(Unit member, int cardNumber)
    {
        if (state != BattleState.SELECTION)
            return;

        // Play the card. If it isn't in the hand, ignore the click.
        if (!member.ChooseCard(cardNumber))
            return;

        handDisplay.Clear(); // remove the buttons

        // Move on to the next party member.
        selectionIndex++;
        PromptNextPartyMemberSelection();
    }

    // How an enemy picks who to attack. If the enemy has an Enemy Behavior
    // assigned, that behavior decides (for example the Bully goes for the party
    // member with the lowest HP). With no behavior, it picks randomly.
    Unit ChooseTargetFor(Unit enemy)
    {
        List<Unit> candidates = AlivePartyMembers();

        if (enemy.enemyBehavior != null)
            return enemy.enemyBehavior.ChooseTarget(enemy, candidates);

        return candidates[Random.Range(0, candidates.Count)];
    }

    // How an enemy picks which card to play, and then plays it.
    // partyCards is the list of cards the party chose this round. The behavior
    // only gets to use it if its "Can See Party Cards" switch is turned on.
    int ChooseCardFor(Unit enemy, List<int> partyCards)
    {
        if (enemy.enemyBehavior != null)
        {
            int card = enemy.enemyBehavior.ChooseCard(enemy, partyCards);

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

        // A) Each living party member attacks the enemy they clicked.
        foreach (Unit member in playerParty)
        {
            if (member.IsDead())
                continue;

            actions.Add(new BattleAction
            {
                actor = member,
                target = member.ChosenTarget,
                cardValue = member.ChosenCard
            });
        }

        // The cards the party chose this round. Enemies are only allowed to look
        // at this if their behavior has "Can See Party Cards" turned on.
        List<int> partyCards = playerParty
            .Where(u => !u.IsDead())
            .Select(u => u.ChosenCard)
            .ToList();

        // B) Each living enemy picks its own target and card, using its
        // personality (Enemy Behavior) if it has one, or random if not.
        foreach (Unit enemy in enemyParty)
        {
            if (enemy.IsDead())
                continue;

            Unit target = ChooseTargetFor(enemy);
            int card = ChooseCardFor(enemy, partyCards);

            actions.Add(new BattleAction
            {
                actor = enemy,
                target = target,
                cardValue = card
            });
        }

        // C) WHIFF RULE: group the attacks by card number. Any group with 2
        // or more attacks means a clash, so ALL attacks in that group are
        // cancelled, no matter which team they're on.
        var groupedByValue = actions.GroupBy(a => a.cardValue);
        foreach (var group in groupedByValue)
        {
            if (group.Count() >= 2)
            {
                foreach (var action in group)
                    action.whiffed = true;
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
                dialogueText.text = action.actor.unitName + "의 공격이 대상을 찾지 못했습니다!";
                AddLog("(" + action.actor.unitName + "의 공격이 빗나갔습니다 - 대상이 이미 쓰러짐)");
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
                    dialogueText.text = "공격이 서로 충돌하여 무효화되었습니다!";
                    AddLog("(" + names + "이(가) 모두 " + action.cardValue + "번을 선택하여 공격이 취소되었습니다)");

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

            // A normal attack: deal the damage and wait for it to finish.
            // "yield return" on another coroutine waits until that one is done.
            yield return ApplyAttack(action.actor, action.target, action.cardValue);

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

        // Everyone has acted and nobody has won yet. Start the next round.
        BeginSelectionPhase();
    }

    // Deals one attack: shows the message, plays the animation, subtracts HP at
    // the moment of impact, and updates the HP bar.
    IEnumerator ApplyAttack(Unit attacker, Unit defender, int cardValue)
    {
        dialogueText.text = attacker.unitName + "이(가) " + defender.unitName + "에게 " + cardValue + "의 피해를 입혔습니다!";
        AddLog("(" + attacker.unitName + "이(가) " + defender.unitName +
            "에게 " + cardValue + "의 피해를 입혔습니다)");

        // The damage itself, packaged as a small function so the animation can
        // trigger it at the exact moment the hit lands.
        System.Action applyDamage = () =>
        {
            // The damage equals the card number.
            defender.TakeDamage(cardValue);

            // Update the defender's HP bar.
            BattleHUD defenderHUD = GetHUDFor(defender);
            if (defenderHUD != null)
                defenderHUD.SetHP(defender.currentHP);
        };

        if (battleAnimator != null)
        {
            // Lunge, hit, react. applyDamage runs at the moment of impact.
            yield return battleAnimator.PlayAttack(attacker, defender,
                GetHUDFor(attacker), GetHUDFor(defender), applyDamage);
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

    // ---------- STEP 4: THE END ----------

    // Shows the win or lose message and stops the battle.
    void EndBattle(bool playerWon)
    {
        if (playerWon)
        {
            state = BattleState.WON;
            dialogueText.text = "전투에서 승리했습니다!";
            AddLog("(모든 적을 물리쳤습니다 - 승리!)");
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
    // then brings up the end screen.
    IEnumerator ShowEndScreen(bool playerWon)
    {
        yield return new WaitForSeconds(1.5f);

        if (endScreen != null)
            endScreen.Show(playerWon);
    }
}