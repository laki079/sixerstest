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
//                 DamageUp   = an ally's attacks deal 150% damage for as many
//                              rounds as its number (this round counts as one).
//                 DamageDown = an enemy's attacks deal 50% damage, the same way.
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
    Shield,   // gives a living ally a shield equal to its number, for this round
    // NEW effects always go at the END of this list. Unity saves an enum as its
    // position (Attack = 0, Heal = 1, ...), so inserting one in the middle would
    // quietly change the effects already saved in your Deck Presets.
    DamageUp,   // an ally's attacks deal more damage for "number" rounds
    DamageDown  // an enemy's attacks deal less damage for "number" rounds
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

    // If this is set, the card is a SPECIAL card (see SpecialCard.cs): it has
    // no number, happens when the round starts, and "number" and "effect" are
    // ignored. Leave it empty for a normal frame.
    public SpecialCard special;

    // Which place in the deck this card came from (0 = first frame). Set by
    // Unit.BuildFrames. [System.NonSerialized] keeps it out of the Inspector
    // and out of saved assets, because it only matters during a battle.
    [System.NonSerialized]
    public int frameIndex;

    // True for a special card.
    public bool IsSpecial
    {
        get { return special != null; }
    }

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

    // True if this card is aimed at ALLIES (Heal, Shield, DamageUp) instead of
    // enemies (Attack, DamageDown). BattleSystem uses this to decide which panels
    // to light up. (A special card counts as "allies": it is played on yourself.)
    // (A "property": it looks like a variable but runs a tiny check each time.)
    public bool TargetsAllies
    {
        get
        {
            return IsSpecial
                || effect == CardEffect.Heal
                || effect == CardEffect.Shield
                || effect == CardEffect.DamageUp;
        }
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

            case CardEffect.DamageUp:
                return "강화";

            case CardEffect.DamageDown:
                return "약화";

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

            case CardEffect.DamageUp:
                return new Color(1f, 0.75f, 0.5f);   // orange

            case CardEffect.DamageDown:
                return new Color(0.8f, 0.68f, 1f);   // purple

            case CardEffect.Attack:
            default:
                return new Color(1f, 0.96f, 0.82f);
        }
    }
}