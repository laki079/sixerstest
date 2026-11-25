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
    public int unitLevel;

    public int maxHP;
    public int currentHP;

    // ---------- DECK SETTINGS ----------
    // Drag a DeckPreset asset here to give this unit a reusable deck
    // (for example six 3s, or a deck with a Heal card). If this is left
    // empty, the Starting Deck list below is used.
    public DeckPreset deckPreset;

    // Backup deck of plain attack cards, typed directly on this unit when no
    // preset is assigned. (It can't hold special cards. Use a preset for those.)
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

    // The effect the player chose for each frame on the loadout screen (frame 0,
    // frame 1, and so on, in deck order). Empty until the player has chosen.
    private List<CardEffect> loadout;

    // Special cards won on the map: frame position -> the special card that
    // replaces that frame. Empty when there are none.
    private Dictionary<int, SpecialCard> specialFrames = new Dictionary<int, SpecialCard>();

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
    // player's loadout applied. A frame's number is its speed AND its strength;
    // its effect decides what that strength does (an empty frame, effect Attack,
    // deals damage).
    public List<Card> BuildFrames()
    {
        List<Card> frames = new List<Card>();

        // Use the preset if it has any frames in either of its lists.
        bool usePreset = deckPreset != null &&
            (deckPreset.cards.Count > 0 || deckPreset.specialCards.Count > 0);

        if (usePreset)
        {
            // Plain numbers become empty frames.
            foreach (int number in deckPreset.cards)
                frames.Add(new Card(number));

            // Special cards are frames that START with an effect. They are COPIED,
            // so changing one never changes the preset asset itself.
            foreach (Card special in deckPreset.specialCards)
            {
                Card copy = new Card(special.number, special.effect);
                copy.special = special.special; // a special card, if one is set
                frames.Add(copy);
            }
        }
        else
        {
            foreach (int number in startingDeck)
                frames.Add(new Card(number));
        }

        // Apply the player's choices: frame number i gets the i-th chosen effect.
        if (loadout != null)
        {
            for (int i = 0; i < frames.Count && i < loadout.Count; i++)
                frames[i].effect = loadout[i];
        }

        // Swap in the special cards won on the map.
        foreach (KeyValuePair<int, SpecialCard> pair in specialFrames)
        {
            if (pair.Key < frames.Count)
                frames[pair.Key].special = pair.Value;
        }

        // Remember each card's place in the deck, so spent cards can be found
        // again (see ReturnSpentCards).
        for (int i = 0; i < frames.Count; i++)
            frames[i].frameIndex = i;

        return frames;
    }

    // Puts SPENT cards back into the hand. A card is "spent" if its frame is in
    // the deck but not in the hand right now. "allowed" decides, for each spent
    // card, whether it may come back (special cards use this to leave some out).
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

    // Spends a card WITHOUT making it this round's play. Used by free special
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

    // Stores the player's loadout (one effect per frame) and refills the hand
    // so the new effects take effect straight away.
    public void SetLoadout(List<CardEffect> effects)
    {
        loadout = new List<CardEffect>(effects);
        ResetHand();
    }

    // Stores the special cards won on the map (frame position -> special card)
    // and refills the hand so they show up straight away.
    public void SetSpecialCards(Dictionary<int, SpecialCard> cards)
    {
        specialFrames = new Dictionary<int, SpecialCard>(cards);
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

    // ---------- HEALTH ----------

    // ---------- SHIELD ----------
    // Damage this unit will soak up before losing any HP. Shield cards add to it,
    // and BattleSystem clears it at the end of every round.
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

    // Subtracts HP. The shield soaks up damage first, and only what is left over
    // reaches HP. Returns true if this unit died. Damage equals the card number.
    public bool TakeDamage(int dmg)
    {
        // The shield absorbs as much as it can, and is used up by that much.
        int absorbed = Mathf.Min(Shield, dmg);
        Shield -= absorbed;
        dmg -= absorbed;

        currentHP -= dmg;

        if (currentHP <= 0)
        {
            // Never let HP go below zero, so the bar and text look right.
            currentHP = 0;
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