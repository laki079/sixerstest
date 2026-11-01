using UnityEngine;

// WHAT THIS FILE IS
// A "card" is a FRAME with a number, plus an optional effect inside it.
//
//   THE NUMBER  sets two things at once: how FAST the card is (lower goes
//               first) and how STRONG it is.
//   THE EFFECT  decides what that strength does:
//                 Attack  = the frame is EMPTY. It deals damage equal to its number.
//                 Heal    = it restores HP equal to its number to a living ally.
//                 Shield  = it gives a living ally a shield equal to its number.
//                           The shield soaks up damage before HP is touched,
//                           stacks with other shields, and disappears at the end
//                           of the round.
//
// So a frame "4" is always speed 4. Empty it hits for 4; with Heal inside it
// heals 4; with Shield inside it shields 4. The speed never changes, only what
// the strength is used for.
//
// To add another effect later, add a name to CardEffect, a display name and
// color in CardEffectInfo below, and handle it in BattleSystem.

public enum CardEffect
{
    Attack,   // an EMPTY frame: deals damage equal to its number
    Heal,     // restores HP equal to its number to a living ally
    Shield    // gives a living ally a shield equal to its number, for this round
}

// [System.Serializable] lets Unity show a Card in the Inspector, so you can
// fill in frames that start with an effect inside a Deck Preset.
[System.Serializable]
public class Card
{
    // The number on the frame. Lower = faster. Also its strength.
    public int number;

    // What's inside the frame.
    public CardEffect effect = CardEffect.Heal;

    // Unity needs a constructor with no inputs to create cards from the Inspector.
    // (A NEW entry in a Deck Preset's "Special Cards" list starts as a Heal.)
    public Card() { }

    // An empty frame: it just attacks.
    public Card(int number)
    {
        this.number = number;
        this.effect = CardEffect.Attack;
    }

    // A frame with a specific effect inside.
    public Card(int number, CardEffect effect)
    {
        this.number = number;
        this.effect = effect;
    }

    // True if this card is aimed at ALLIES (Heal and Shield) instead of enemies
    // (Attack). BattleSystem uses this to decide which panels to light up.
    // (A "property": it looks like a variable but runs a tiny check each time.)
    public bool TargetsAllies
    {
        get { return effect == CardEffect.Heal || effect == CardEffect.Shield; }
    }
}

// Names and colors for each effect, used by the loadout screen.
// "static" means this is just a toolbox of functions: there is no object to create.
public static class CardEffectInfo
{
    // The name shown to the player.
    public static string DisplayName(CardEffect effect)
    {
        switch (effect)
        {
            case CardEffect.Heal:
                return "치료";

            case CardEffect.Shield:
                return "방어";

            case CardEffect.Attack:
            default:
                return "공격";
        }
    }

    // The color a frame is tinted with.
    public static Color Tint(CardEffect effect)
    {
        switch (effect)
        {
            case CardEffect.Heal:
                return new Color(0.6f, 1f, 0.7f);

            case CardEffect.Shield:
                return new Color(0.65f, 0.82f, 1f);

            case CardEffect.Attack:
            default:
                return new Color(1f, 0.96f, 0.82f);
        }
    }
}