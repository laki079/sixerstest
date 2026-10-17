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
    // (for example six 3s). If this is left empty, the list below is used.
    public DeckPreset deckPreset;

    // Backup deck, typed directly on this unit when no preset is assigned.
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
    private List<int> hand = new List<int>();

    // The card picked this round.
    // "{ get; private set; }" means: anyone can READ it, but only this
    // script can CHANGE it. That stops other scripts changing it by accident.
    public int ChosenCard { get; private set; }

    // The enemy this unit is attacking this round (only used by party members).
    // "{ get; set; }" means anyone can read AND change it. BattleSystem sets
    // this when the player clicks an enemy.
    public Unit ChosenTarget { get; set; }

    // Awake() runs automatically when the unit is created (spawned).
    void Awake()
    {
        // Start the battle with a full hand.
        ResetHand();
    }

    // ---------- DECK / HAND ----------

    // Refills the hand with the full deck. Used at the start, and again
    // automatically whenever the hand runs out (the "instant reshuffle" rule).
    public void ResetHand()
    {
        // Pick which deck to use: the preset if there is one with cards in it,
        // otherwise the backup list. "a ? b : c" means "if a then b, else c".
        List<int> source = (deckPreset != null && deckPreset.cards.Count > 0)
            ? deckPreset.cards
            : startingDeck;

        // Safety: an empty deck would crash the game later, so use one "1" card.
        if (source.Count == 0)
        {
            Debug.LogWarning(unitName + " has an empty deck - using a single card of 1.");
            hand = new List<int> { 1 };
            return;
        }

        // "new List<int>(source)" makes a COPY, so playing cards from the hand
        // never changes the original deck.
        hand = new List<int>(source);
    }

    // Lets other scripts see the current hand (used to draw the buttons).
    public List<int> GetHand()
    {
        return hand;
    }

    // True if this card number is still in the hand.
    public bool HasCard(int number)
    {
        return hand.Contains(number);
    }

    // Plays a card. Returns true if it worked, false if the card isn't in hand.
    // The card is used up the moment it is chosen, even if the attack later
    // gets cancelled or interrupted.
    public bool ChooseCard(int number)
    {
        if (!hand.Contains(number))
            return false;

        // Remove() takes out ONE copy, so a deck with three 3s keeps two.
        hand.Remove(number);
        ChosenCard = number;

        // If that was the last card, refill the hand immediately.
        if (hand.Count == 0)
            ResetHand();

        return true;
    }

    // Picks a random card from the hand. This is the simple enemy "AI".
    public int ChooseRandomCard()
    {
        // Random.Range(0, 5) gives 0 to 4 (the top number is NOT included),
        // which is exactly the valid positions in a list of 5 items.
        int index = Random.Range(0, hand.Count);
        int chosen = hand[index];
        ChooseCard(chosen);
        return chosen;
    }

    // ---------- HEALTH ----------

    // Subtracts HP. Returns true if this unit died. Damage equals the card number.
    public bool TakeDamage(int dmg)
    {
        currentHP -= dmg;

        if (currentHP <= 0)
        {
            // Never let HP go below zero, so the bar and text look right.
            currentHP = 0;
            return true; // dead
        }
        return false;
    }

    // Restores HP, but never above the maximum. (Not used right now,
    // since attacks are the only action, but it is ready for later.)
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