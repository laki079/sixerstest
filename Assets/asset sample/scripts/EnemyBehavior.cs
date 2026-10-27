using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// WHAT THIS FILE IS
// An "Enemy Behavior" is a personality you can give to an enemy. It decides
// two things for that enemy each round: WHO to attack and WHICH CARD to play.
// Like a Deck Preset, it is a small asset file you drag onto an enemy's prefab.
// An enemy with no behavior assigned just picks randomly.
//
// HOW TO USE IT
// Right-click in the Project window > Create > Battle > Enemy Behavior,
// choose its settings in the Inspector, then drag it onto the enemy
// prefab's "Enemy Behavior" field (on the Unit component).
//
// THE PERSONALITIES (each one is just a different combination of settings)
//   Bully      Target Strategy: Lowest HP
//              Always goes after the weakest party member.
//   Berserker  Card Strategy: Highest
//              Always plays the strongest card it has left.
//   Coward     Card Strategy: Low When Hurt   (+ Low HP Threshold)
//              Plays random cards while healthy, but once its HP drops to the
//              threshold it only plays its weakest (fastest) card.
//   Clasher    Card Strategy: Match Party Card   AND   Can See Party Cards = ON
//              Peeks at the party's cards and tries to play the same number, so
//              both attacks cancel. It goes for the strongest party card it can match.
//
// You can also mix them, for example a Bully + Berserker that hunts the
// weakest party member with big hits.

// How the enemy chooses WHO to attack.
public enum TargetStrategy
{
    Random,    // any living party member, chosen by chance
    LowestHP   // "Bully": the living party member with the least HP
               // To add a new targeting style later, add a name here and a matching
               // "case" in ChooseTarget below.
}

// How the enemy chooses WHICH CARD to play.
public enum CardStrategy
{
    Random,          // any card left in its hand, chosen by chance
    Highest,         // "Berserker": always the highest card in its hand
    LowWhenHurt,     // "Coward": the lowest card once its HP is low, otherwise random
    MatchPartyCard   // "Clasher": copies a party card to cancel it (needs Can See Party Cards)
                     // To add a new card personality later, add a name here and a matching
                     // "case" in ChooseCard below.
}

// This line adds "Battle > Enemy Behavior" to Unity's Create menu.
[CreateAssetMenu(fileName = "NewBehavior", menuName = "Battle/Enemy Behavior")]
public class EnemyBehavior : ScriptableObject
{
    // These show up as dropdown menus in the Inspector.
    public CardStrategy cardStrategy = CardStrategy.Random;
    public TargetStrategy targetStrategy = TargetStrategy.Random;

    // Only used by "Low When Hurt" (the Coward).
    // When the enemy's HP is at or below this fraction of its max HP, it starts
    // playing its lowest card. 0.5 means half HP, 0.25 means a quarter.
    // [Range(0f, 1f)] shows it as a slider in the Inspector.
    [Range(0f, 1f)]
    public float lowHPThreshold = 0.5f;

    // THE PEEKING SWITCH
    // Off  = the enemy plays fair and cannot see what the party picked this round.
    // On   = the enemy is allowed to look at the party's chosen cards.
    // "Match Party Card" (the Clasher) only works when this is ON.
    public bool canSeePartyCards = false;

    // Picks who this enemy attacks.
    //   self       = the enemy that is choosing
    //   candidates = the living party members it is allowed to attack
    public Unit ChooseTarget(Unit self, List<Unit> candidates)
    {
        // "switch" runs different code depending on the strategy chosen.
        switch (targetStrategy)
        {
            case TargetStrategy.LowestHP:
                {
                    // Find the smallest HP among the candidates...
                    int lowestHP = candidates.Min(u => u.currentHP);

                    // ...keep everyone who has exactly that much HP...
                    List<Unit> weakest = candidates.Where(u => u.currentHP == lowestHP).ToList();

                    // ...and if several are tied, pick one of them by chance.
                    return weakest[Random.Range(0, weakest.Count)];
                }

            case TargetStrategy.Random:
            default:
                return candidates[Random.Range(0, candidates.Count)];
        }
    }

    // Picks which card this enemy plays, and returns that card.
    // (The caller is the one that actually spends the card from the hand.)
    // Behaviors look at a card's NUMBER only, so a Heal card in the hand is
    // treated like an attack card with the same number.
    //   self       = the enemy that is choosing
    //   partyCards = the NUMBERS of the cards the party chose this round
    public Card ChooseCard(Unit self, List<int> partyCards)
    {
        List<Card> hand = self.GetHand();

        // Apply the peeking switch: if it's off, the party's cards stay hidden (null).
        List<int> visiblePartyCards = canSeePartyCards ? partyCards : null;

        switch (cardStrategy)
        {
            // BERSERKER: always the strongest card left.
            case CardStrategy.Highest:
                return HighestCard(hand);

            // COWARD: random while healthy, weakest card once hurt.
            case CardStrategy.LowWhenHurt:
                {
                    // HP as a fraction of max: 1.0 = full, 0.5 = half.
                    // (The "(float)" stops C# from rounding the division down to a whole number.)
                    float hpFraction = self.maxHP > 0 ? (float)self.currentHP / self.maxHP : 1f;

                    if (hpFraction <= lowHPThreshold)
                        return LowestCard(hand);

                    return RandomCard(hand);
                }

            // CLASHER: copy a party card so both attacks cancel out.
            case CardStrategy.MatchPartyCard:
                {
                    // It can't match what it can't see, so with peeking off it plays randomly.
                    if (visiblePartyCards == null)
                        return RandomCard(hand);

                    // Which of its cards match a number the party played?
                    List<Card> matches = hand.Where(c => visiblePartyCards.Contains(c.number)).ToList();

                    // No match in its hand? Nothing to copy, so play randomly.
                    if (matches.Count == 0)
                        return RandomCard(hand);

                    // Cancel the most dangerous card it can: the highest matching one.
                    return HighestCard(matches);
                }

            case CardStrategy.Random:
            default:
                return RandomCard(hand);
        }
    }

    // ---------- small helpers used above ----------

    // One random card from the list.
    Card RandomCard(List<Card> cards)
    {
        return cards[Random.Range(0, cards.Count)];
    }

    // The card with the biggest number. (If several share it, the first in the hand wins.)
    Card HighestCard(List<Card> cards)
    {
        return cards.OrderByDescending(c => c.number).First();
    }

    // The card with the smallest number. (If several share it, the first in the hand wins.)
    Card LowestCard(List<Card> cards)
    {
        return cards.OrderBy(c => c.number).First();
    }
}