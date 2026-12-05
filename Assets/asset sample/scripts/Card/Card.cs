using UnityEngine;

// WHAT THIS FILE IS
// A "card" is a FRAME with a number, plus an optional EFFECT inside it.
//
//   THE NUMBER  sets three things at once: how FAST the card is (lower goes
//               first), how STRONG it is, and which cards it CLASHES with
//               (same number = all of them whiff).
//   THE EFFECT  an effect asset (see Effects/CardEffect.cs) that decides what the
//               strength does: heal, shield, 강화, 도발, ... Empty (null) = the
//               frame just ATTACKS for damage equal to its number.
//
// So a frame "4" is always speed 4. Empty it hits for 4; with a Heal effect
// inside it heals 4; with a Shield effect it shields 4.

// [System.Serializable] lets Unity show a Card in the Inspector, so you can
// fill in frames that start with an effect inside a Deck Preset.
[System.Serializable]
public class Card
{
    // The number on the frame. Lower = faster. Also its strength.
    public int number;

    // What's inside the frame. Empty = an attack.
    public CardEffect effect;

    // Which place in the deck this card came from (0 = first frame). Set by
    // Unit.BuildFrames. [System.NonSerialized] keeps it out of the Inspector
    // and out of saved assets, because it only matters during a battle.
    [System.NonSerialized]
    public int frameIndex;

    // Unity needs a constructor with no inputs to create cards from the Inspector.
    public Card() { }

    // An empty frame: it just attacks.
    public Card(int number)
    {
        this.number = number;
    }

    // A frame with an effect inside (null = an attack).
    public Card(int number, CardEffect effect)
    {
        this.number = number;
        this.effect = effect;
    }

    // True for an empty frame (a plain attack).
    // (A "property": it looks like a variable but runs a tiny check each time.)
    public bool IsAttack
    {
        get { return effect == null; }
    }

    // True if this card is aimed at the player's OWN side (an Ally or Self
    // effect) instead of the other team (an attack or an Enemy effect).
    public bool TargetsAllies
    {
        get { return effect != null && effect.TargetsAllies; }
    }

    // True for a Self effect (리필, 도발...): it can only be aimed at its user.
    public bool IsSelf
    {
        get { return effect != null && effect.target == EffectTarget.Self; }
    }

    // True for a FREE card: an effect with Uses Turn off.
    public bool IsFree
    {
        get { return effect != null && !effect.usesTurn; }
    }

    // The effect's name, or "공격" for an empty frame.
    public string EffectName
    {
        get { return effect != null ? effect.DisplayName : "공격"; }
    }
}
