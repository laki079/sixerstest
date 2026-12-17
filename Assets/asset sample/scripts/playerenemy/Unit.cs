using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// A "Unit" is one fighter: a party member or an enemy. Every fighter prefab
// has this script on it. It stores the fighter's stats (name, HP), their
// deck of cards, and the card and target they chose this round.
//
// MonoBehaviour is the base class for scripts you can attach to GameObjects.
public class Unit : MonoBehaviour
{
    // ---------- BASIC STATS ----------
    // "public" fields appear in the Inspector, so you can set them per prefab.
    public string unitName;

    public int maxHP;
    public int currentHP;

    // A short Korean description, shown on the party select screen.
    // [TextArea] gives it a bigger, multi-line box in the Inspector.
    [TextArea]
    public string description = "";

    // ---------- SPECIAL ABILITY ----------
    // Drag an Ability asset here (Create > Battle > Ability > ...) to give this
    // character a special ability. Leave it empty for none.
    public CharacterAbility ability;

    // ---------- DECK SETTINGS ----------
    // Drag a DeckPreset asset here to give this unit a reusable deck
    // (for example six 3s, or a deck with a Heal card). If this is left
    // empty, the Starting Deck list below is used.
    public DeckPreset deckPreset;

    // Backup deck of plain attack cards, typed directly on this unit when no
    // preset is assigned. (It can only hold empty frames. Use a preset for effects.)
    public List<int> startingDeck = new List<int> { 1, 2, 3, 4, 5, 6 };

    // ---------- ENEMY PERSONALITY ----------
    // Drag an Enemy Behavior asset here to give an enemy a personality
    // (like the Bully, which targets the weakest party member). Leave it
    // empty and the unit picks randomly. Party members ignore this field.
    public EnemyBehavior enemyBehavior;

    // ---------- BATTLE STATE ----------
    // The cards this unit can still play. "private" means only this script
    // can touch it directly, and it does not show in the Inspector.
    // When a card is played it is removed from here.
    private List<Card> hand = new List<Card>();

    // Effects placed during the run (won on the map): frame position -> the
    // effect now inside that frame. Empty when there are none.
    private Dictionary<int, CardEffect> placedEffects = new Dictionary<int, CardEffect>();

    // DEV ONLY: a whole deck changed in the developer options (see RunMemory's
    // dev-edited decks). null = none; when set, it is used INSTEAD of the Deck
    // Preset and the placed effects.
    // [System.NonSerialized] = Unity must never save or rebuild this field. (When
    // Unity reloads scripts in the Editor it turns an unset list into an EMPTY
    // list, which would look like "a deck with no cards".)
    [System.NonSerialized] private List<Card> deckOverride;

    // A copy of the hand from just BEFORE the last card was chosen, so the
    // choice can be undone. null when there is nothing to undo.
    private List<Card> handBeforeChoice;

    // The card picked this round.
    // "{ get; private set; }" means: anyone can READ it, but only this
    // script can CHANGE it. That stops other scripts changing it by accident.
    public Card ChosenCard { get; private set; }

    // Who this unit's card is aimed at this round: an enemy for an Attack,
    // an ally for a Heal. (Only used by party members. Enemies pick their
    // target in BattleSystem.) "{ get; set; }" means anyone can read AND change
    // it, and BattleSystem sets this when the player clicks a target.
    public Unit ChosenTarget { get; set; }

    // Awake() runs automatically when the unit is created (spawned).
    void Awake()
    {
        // Start the battle with a full hand.
        ResetHand();
    }

    // ---------- DECK / HAND ----------

    // The deck's FRAMES: fresh Card objects, one per frame, in deck order, with the
    // run's placed effects applied. A frame's number is its speed AND its strength;
    // its effect decides what that strength does (an empty frame, effect Attack,
    // deals damage).
    public List<Card> BuildFrames()
    {
        List<Card> frames = new List<Card>();

        // A dev-edited deck replaces everything below (copied, like the preset).
        // An empty one counts as "none" (a deck always has at least one card).
        if (deckOverride != null && deckOverride.Count > 0)
        {
            foreach (Card card in deckOverride)
                frames.Add(new Card(card.number, card.effect));

            for (int i = 0; i < frames.Count; i++)
                frames[i].frameIndex = i;
            return frames;
        }

        // Use the preset if it has any frames in either of its lists.
        bool usePreset = deckPreset != null &&
            (deckPreset.cards.Count > 0 || deckPreset.effectCards.Count > 0);

        if (usePreset)
        {
            // Plain numbers become empty frames.
            foreach (int number in deckPreset.cards)
                frames.Add(new Card(number));

            // Frames that START with an effect. They are COPIED, so changing one
            // never changes the preset asset itself.
            foreach (Card preset in deckPreset.effectCards)
                frames.Add(new Card(preset.number, preset.effect));
        }
        else
        {
            foreach (int number in startingDeck)
                frames.Add(new Card(number));
        }

        // Put in the effects placed during the run (won on the map). They
        // replace whatever the preset had in those frames.
        foreach (KeyValuePair<int, CardEffect> pair in placedEffects)
        {
            if (pair.Key < frames.Count)
                frames[pair.Key].effect = pair.Value;
        }

        // Remember each card's place in the deck, so spent cards can be found
        // again (see ReturnSpentCards).
        for (int i = 0; i < frames.Count; i++)
            frames[i].frameIndex = i;

        return frames;
    }

    // Puts SPENT cards back into the hand. A card is "spent" if its frame is in
    // the deck but not in the hand right now. "allowed" decides, for each spent
    // card, whether it may come back (effects like 리필 use this to leave some out).
    // Returns how many came back.
    // (System.Func<Card, bool> = "a function that takes a Card and answers true
    // or false". The caller passes it in as "c => ...".)
    public int ReturnSpentCards(System.Func<Card, bool> allowed)
    {
        int returned = 0;

        foreach (Card frame in SpentCards())
        {
            if (allowed(frame))
            {
                ReturnCard(frame);
                returned++;
            }
        }

        return returned;
    }

    // The deck's frames that are NOT in the hand right now (fresh copies).
    public List<Card> SpentCards()
    {
        List<Card> spent = new List<Card>();

        foreach (Card frame in BuildFrames())
        {
            if (!hand.Exists(c => c.frameIndex == frame.frameIndex))
                spent.Add(frame);
        }

        return spent;
    }

    // Puts one spent card back into the hand, keeping the hand in deck order
    // (so it looks the same as a fresh hand).
    public void ReturnCard(Card frame)
    {
        if (frame == null || hand.Exists(c => c.frameIndex == frame.frameIndex))
            return;

        hand.Add(frame);
        hand.Sort((a, b) => a.frameIndex.CompareTo(b.frameIndex));
    }

    // Spends a card WITHOUT making it this round's play. Used by free
    // cards. Like ChooseCard, an empty hand refills straight away.
    public bool SpendCard(Card card)
    {
        if (card == null || !hand.Contains(card))
            return false;

        hand.Remove(card);

        if (hand.Count == 0)
            ResetHand();

        return true;
    }

    // Stores the effects placed during the run (frame position -> effect) and
    // refills the hand so they show up straight away.
    public void SetPlacedEffects(Dictionary<int, CardEffect> effects)
    {
        placedEffects = new Dictionary<int, CardEffect>(effects);
        ResetHand();
    }

    // DEV ONLY: uses a dev-edited deck (null = back to the normal deck) and
    // refills the hand so it shows up straight away.
    public void SetDeckOverride(List<Card> deck)
    {
        deckOverride = (deck != null && deck.Count > 0) ? new List<Card>(deck) : null;
        ResetHand();
    }

    // Refills the hand with the full deck. Used at the start, and again
    // automatically whenever the hand runs out (the "instant reshuffle" rule).
    public void ResetHand()
    {
        hand = BuildFrames();

        // Safety: an empty deck would crash the game later, so use one "1" card.
        if (hand.Count == 0)
        {
            Debug.LogWarning(unitName + " has an empty deck - using a single card of 1.");
            hand.Add(new Card(1));
        }
    }

    // Lets other scripts see the current hand (used to draw the buttons).
    public List<Card> GetHand()
    {
        return hand;
    }

    // Plays a card. Returns true if it worked, false if the card isn't in hand.
    // The card is used up the moment it is chosen, even if the attack or heal
    // later gets cancelled or interrupted.
    public bool ChooseCard(Card card)
    {
        if (card == null || !hand.Contains(card))
            return false;

        // Remember the hand as it is now, in case the player undoes this choice.
        // "new List<Card>(hand)" makes a separate COPY of the list. Without
        // "new", both names would point at the same list, and removing the card
        // below would remove it from the "backup" too.
        handBeforeChoice = new List<Card>(hand);

        // Cards are objects, so this removes exactly THIS card, even if the
        // hand holds another card with the same number.
        hand.Remove(card);
        ChosenCard = card;

        // If that was the last card, refill the hand immediately.
        if (hand.Count == 0)
            ResetHand();

        return true;
    }

    // Takes back the last chosen card: the hand goes back to exactly how it was
    // before that choice (even if choosing it had refilled the hand), and the
    // card and target are forgotten. Returns false if there is nothing to undo.
    public bool UndoChoice()
    {
        if (handBeforeChoice == null)
            return false;

        hand = handBeforeChoice;
        handBeforeChoice = null; // only one step of undo per unit
        ChosenCard = null;
        ChosenTarget = null;
        return true;
    }

    // Picks a random card from the hand. This is the simple enemy "AI".
    public Card ChooseRandomCard()
    {
        // Random.Range(0, 5) gives 0 to 4 (the top number is NOT included),
        // which is exactly the valid positions in a list of 5 items.
        Card chosen = hand[Random.Range(0, hand.Count)];
        ChooseCard(chosen);
        return chosen;
    }

    // ---------- SHIELD ----------
    // Damage this unit will soak up before losing any HP. Shield cards add to it,
    // and BattleSystem shrinks it at the end of every round (DecayAllShields).
    // ("{ get; private set; }" = anyone can read it, only this script changes it.)
    public int Shield { get; private set; }

    // Adds to the shield. Shields STACK, so a second shield adds on top of the first.
    public void AddShield(int amount)
    {
        Shield += amount;
    }

    // Removes the shield completely.
    public void ClearShield()
    {
        Shield = 0;
    }

    // Sets the shield to exactly "amount" (never below 0).
    public void SetShield(int amount)
    {
        Shield = Mathf.Max(0, amount);
    }

    // ---------- DAMAGE UP / DOWN ----------
    // How many more rounds this unit's attacks are boosted (DamageUp) or
    // weakened (DamageDown). 0 = not active. BattleSystem decides HOW MUCH they
    // change the damage; the unit only remembers how long they last.
    public int DamageUpRounds { get; private set; }
    public int DamageDownRounds { get; private set; }

    // Starts (or extends) a boost. Playing it again does NOT add the rounds
    // together: the longer of the two durations is kept.
    // Mathf.Max(a, b) gives whichever number is bigger.
    public void AddDamageUp(int rounds)
    {
        DamageUpRounds = Mathf.Max(DamageUpRounds, rounds);
    }

    public void AddDamageDown(int rounds)
    {
        DamageDownRounds = Mathf.Max(DamageDownRounds, rounds);
    }

    // Counts one round off each effect. BattleSystem calls this at the end of
    // every round, so the round the card was played in counts as one.
    public void TickDamageEffects()
    {
        if (DamageUpRounds > 0) DamageUpRounds--;
        if (DamageDownRounds > 0) DamageDownRounds--;
    }

    // ---------- HEALTH ----------

    // Subtracts HP. The shield soaks up damage first, and only what is left over
    // reaches HP. Returns true if this unit died. Damage equals the card number.
    // ignoreShield = true: the shield is skipped and left as it is (관통).
    public bool TakeDamage(int dmg, bool ignoreShield = false)
    {
        // The shield absorbs as much as it can, and is used up by that much.
        int absorbed = ignoreShield ? 0 : Mathf.Min(Shield, dmg);
        Shield -= absorbed;
        dmg -= absorbed;

        currentHP -= dmg;

        if (currentHP <= 0)
        {
            // Never let HP go below zero, so the bar and text look right.
            currentHP = 0;

            // A knocked-out unit loses any shield left (shields last between
            // rounds, so a revived unit would otherwise come back with it).
            Shield = 0;
            return true; // dead
        }
        return false;
    }

    // Restores HP, but never above the maximum. Used by Heal cards.
    public void Heal(int amount)
    {
        currentHP += amount;
        if (currentHP > maxHP)
            currentHP = maxHP;
    }

    // Handy shortcut so other scripts can write unit.IsDead().
    public bool IsDead()
    {
        return currentHP <= 0;
    }
}