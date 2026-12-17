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
//              Peeks at the party's HANDS (enemies choose before the party) and
//              plays the number the most party members could play, hoping to
//              cancel one. Ties: the highest number.
//
// EFFECTS: every enemy (with or without a behavior) only plays effect cards
// that are useful right now (CardEffect.IsUsefulFor: no Heal when nobody is
// hurt...) and aims them well (CardEffect.BestTargetFor: Heal the most hurt
// ally, Shield the weakest...). The strategies below pick among those.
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
    MatchPartyCard   // "Clasher": guesses a party number to cancel it (needs Can See Party Cards)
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
    // Off  = the enemy plays fair and cannot see the party's hands.
    // On   = the enemy is allowed to look at the cards in the party's hands.
    // "Match Party Card" (the Clasher) only works when this is ON.
    public bool canSeePartyCards = false;

    // TEAMWORK: On (the normal) = this enemy avoids numbers its teammates have
    // already picked this round, so their cards don't cancel each other out
    // (unless every card it could play clashes). Off = it doesn't care, for
    // special behaviors that clash on purpose.
    public bool avoidAllyClash = true;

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
    // Enemies choose at the START of the round, before the party.
    // Only USEFUL cards are considered (see UsefulCards); the strategy then
    // picks among them by NUMBER.
    //   self   = the enemy that is choosing
    //   party  = the living party members (the Clasher peeks at their hands)
    //   battle = the battle (the effects use it to tell if they are useful)
    //   allyNumbers = the numbers its teammates already picked this round
    public Card ChooseCard(Unit self, List<Unit> party, BattleSystem battle, List<int> allyNumbers)
    {
        List<Card> hand = UsefulCards(self, battle);
        if (avoidAllyClash)
            hand = AvoidNumbers(hand, allyNumbers);

        // Apply the peeking switch: if it's off, the party's hands stay hidden (null).
        List<int> visiblePartyCards = canSeePartyCards ? NumbersInHands(party) : null;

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

            // CLASHER: guess a number the party is likely to play, so the cards
            // cancel out. It plays the number that the MOST party members still
            // hold (ties: the highest, the most dangerous to let through).
            case CardStrategy.MatchPartyCard:
                {
                    // It can't guess from what it can't see, so with peeking off it plays randomly.
                    if (visiblePartyCards == null)
                        return RandomCard(hand);

                    Card best = null;
                    int bestCount = 0;
                    foreach (Card card in hand)
                    {
                        // How many party members hold this number? (Count with a
                        // condition = "how many of the list match this".)
                        int count = visiblePartyCards.Count(n => n == card.number);
                        if (count > bestCount || (count == bestCount && count > 0 && card.number > best.number))
                        {
                            best = card;
                            bestCount = count;
                        }
                    }

                    // No number in common? Nothing to guess, so play randomly.
                    return best != null ? best : RandomCard(hand);
                }

            case CardStrategy.Random:
            default:
                return RandomCard(hand);
        }
    }

    // ---------- small helpers used above ----------

    // The cards in the enemy's hand that are worth playing now: attacks always,
    // effects only when their IsUsefulFor says so (no Heal when nobody is
    // hurt, no 강화 when every ally already has it...). If NONE are useful,
    // the whole hand (it has to play something). Static, so enemies with no
    // behavior use it too (see BattleSystem.ChooseCardFor).
    public static List<Card> UsefulCards(Unit self, BattleSystem battle)
    {
        List<Card> hand = self.GetHand();
        List<Card> useful = hand.Where(c => c.IsAttack || c.effect.IsUsefulFor(self, battle)).ToList();
        return useful.Count > 0 ? useful : hand;
    }

    // The cards whose number is NOT in "numbers" (so a teammate's card isn't
    // cancelled). If every card's number is taken, all of them (it has to
    // play something). Static, so enemies with no behavior use it too.
    public static List<Card> AvoidNumbers(List<Card> cards, List<int> numbers)
    {
        if (numbers == null || numbers.Count == 0)
            return cards;

        List<Card> free = cards.Where(c => !numbers.Contains(c.number)).ToList();
        return free.Count > 0 ? free : cards;
    }

    // Every card NUMBER in the party's hands, one entry per member per number
    // (a member holding two 3s counts once), so counting a number = how many
    // members could play it.
    static List<int> NumbersInHands(List<Unit> party)
    {
        List<int> numbers = new List<int>();
        foreach (Unit member in party)
        {
            if (member == null || member.IsDead())
                continue;
            numbers.AddRange(member.GetHand().Select(c => c.number).Distinct());
        }
        return numbers;
    }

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
